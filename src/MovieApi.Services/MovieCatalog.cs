using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <summary>
/// Coordinates movie catalog queries, movie changes, and cast assignments through the unit of work.
/// </summary>
public sealed partial class MovieCatalog(IUnitOfWork work, ILogger<MovieCatalog> logger) : IMovieService
{
    private const int DocumentaryCastLimit = 10;
    private const decimal DocumentaryBudgetLimit = 1_000_000m;
    private const decimal MaximumStoredBudget = 999_999_999_999_999.9999m;

    [LoggerMessage(1, LogLevel.Information, "Created movie {MovieId}")]
    private partial void LogMovieCreated(int movieId);

    [LoggerMessage(2, LogLevel.Warning, "Cast edit conflict for movie {MovieId} during {Stage}")]
    private partial void LogCastConflict(int movieId, string stage);

    public Task<PagedResult<MovieDto>> ListAsync(string? genre, int? year, string? actor, PageRequest page,
        CancellationToken cancellationToken) => work.Movies.ListAsync(genre, year, actor, page, cancellationToken);

    public Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken) =>
        work.Movies.FindSummaryAsync(id, cancellationToken);

    public Task<MovieDetailDto?> FindDetailAsync(int id, CancellationToken cancellationToken) =>
        work.Movies.FindDetailAsync(id, cancellationToken);

    public Task<CastAssignmentResult> AssignRoleAsync(
        int movieId, int actorId, string role, CancellationToken cancellationToken) =>
        work.CastAssignments.AssignRoleAsync(movieId, actorId, role,
            genres => IsDocumentary(genres) ? DocumentaryCastLimit : null, cancellationToken);

    public Task<(List<Movie> Items, int Total)> ReadPageAsync(string? title, int startIndex, int? count,
        Func<IQueryable<Movie>, IOrderedQueryable<Movie>> sort, CancellationToken cancellationToken) =>
        work.Movies.ReadPageAsync(title, startIndex, count, sort, cancellationToken);

    public Task<string[]> ListGenreNamesAsync(CancellationToken cancellationToken) =>
        work.Movies.ListGenreNamesAsync(cancellationToken);

    public Task<ActorDto[]> ListCastActorsAsync(CancellationToken cancellationToken) =>
        work.Actors.ListForCastAsync(cancellationToken);

    public async Task<CastEditState?> FindCastForEditAsync(int id, CancellationToken cancellationToken)
    {
        var movie = await work.Movies.FindWithCastForUpdateAsync(id, cancellationToken);
        return movie is null ? null : new CastEditState(movie.Title, movie.CatalogVersion,
            movie.Cast.OrderBy(member => member.ActorId)
                .Select(member => new CastEntry { ActorId = member.ActorId, Role = member.Role }).ToArray());
    }

    public async Task<MovieWriteResult> UpdateCastAsync(int id, Guid version, IReadOnlyList<CastEntry> cast,
        CancellationToken cancellationToken)
    {
        var movie = await work.Movies.FindWithCastForUpdateAsync(id, cancellationToken);
        if (movie is null)
        {
            return new(MovieWriteStatus.Missing);
        }

        if (movie.CatalogVersion != version)
        {
            LogCastConflict(id, "version check");
            return new(MovieWriteStatus.Conflict);
        }

        var unassigned = movie.Cast.Where(member => member.Role is null).Select(member => member.ActorId).ToHashSet();
        var error = await ValidateCastAsync(cast, movie.Genres, cancellationToken, unassigned);
        if (error is not null)
        {
            return new(MovieWriteStatus.InvalidCast, CastError: error);
        }

        var requested = cast.ToDictionary(member => member.ActorId);
        foreach (var member in movie.Cast.ToArray())
        {
            if (requested.Remove(member.ActorId, out var entry))
            {
                member.Role = string.IsNullOrWhiteSpace(entry.Role) ? null : entry.Role.Trim();
            }
            else
            {
                movie.Cast.Remove(member);
            }
        }

        foreach (var entry in requested.Values)
        {
            movie.Cast.Add(new MovieActor { ActorId = entry.ActorId, Role = entry.Role!.Trim() });
        }

        movie.CatalogVersion = Guid.NewGuid();
        try
        {
            await work.CompleteAsync(cancellationToken);
            return new(MovieWriteStatus.Saved);
        }
        catch (PersistenceConcurrencyException)
        {
            LogCastConflict(id, "save");
            return new(MovieWriteStatus.Conflict);
        }
        catch (CastActorMissingException exception)
        {
            return new(MovieWriteStatus.InvalidCast, CastError: exception.Message);
        }
    }

    public Task<MovieWriteResult> CreateAsync(MovieCreateDto input, CancellationToken cancellationToken) =>
        CreateWithCastAsync(input, [], cancellationToken);

    public async Task<MovieWriteResult> CreateWithCastAsync(MovieCreateDto input, IReadOnlyList<CastEntry> cast,
        CancellationToken cancellationToken)
    {
        var (genres, error) = await ResolveGenresAsync(input.Genres, cancellationToken);
        if (error is not null)
        {
            return new(MovieWriteStatus.InvalidGenres, GenreError: error);
        }

        var movie = new Movie
        {
            Title = input.Title,
            Year = input.Year,
            Duration = input.Duration,
            ContentRating = input.ContentRating
        };
        foreach (var genre in genres)
        {
            movie.Genres.Add(genre);
        }

        var castError = await ValidateCastAsync(cast, genres, cancellationToken);
        if (castError is not null)
        {
            return new(MovieWriteStatus.InvalidCast, CastError: castError);
        }

        foreach (var member in cast)
        {
            movie.Cast.Add(new MovieActor { ActorId = member.ActorId, Role = member.Role!.Trim() });
        }

        work.Movies.Add(movie);
        try
        {
            await work.CompleteAsync(cancellationToken);
        }
        catch (DuplicateMovieTitleException)
        {
            return new(MovieWriteStatus.DuplicateTitle);
        }
        catch (CastActorMissingException exception)
        {
            return new(MovieWriteStatus.InvalidCast, CastError: exception.Message);
        }

        LogMovieCreated(movie.Id);
        var names = movie.Genres.Select(genre => genre.Name).Order(StringComparer.OrdinalIgnoreCase).ToArray();
        var summary = new MovieDto(movie.Id, movie.Title, movie.Year, names, movie.Duration)
        {
            ContentRating = movie.ContentRating
        };
        return new(MovieWriteStatus.Saved, summary);
    }

    public async Task<MovieWriteResult> UpdateAsync(int id, MovieUpdateDto request, CancellationToken cancellationToken)
    {
        var movie = await work.Movies.FindForUpdateAsync(id, cancellationToken);
        if (movie is null)
        {
            return new(MovieWriteStatus.Missing);
        }

        return await SaveEditAsync(movie, request, details: null, cancellationToken);
    }

    public async Task<MovieWriteResult> PatchAsync(
        int id, Func<MoviePatchDto, bool> applyChanges, CancellationToken cancellationToken)
    {
        var movie = await work.Movies.FindForUpdateAsync(id, cancellationToken);
        if (movie is null)
        {
            return new(MovieWriteStatus.Missing);
        }

        var input = new MoviePatchDto
        {
            Title = movie.Title,
            Year = movie.Year,
            Duration = movie.Duration,
            ContentRating = movie.ContentRating,
            Genres = movie.Genres.Select(genre => genre.Name).ToArray(),
            Details = movie.Details is { } details
                ? new MovieDetailsPatchDto
                {
                    Synopsis = details.Synopsis, Language = details.Language, Budget = details.Budget
                }
                : null
        };
        if (!applyChanges(input))
        {
            return new(MovieWriteStatus.InvalidPatch);
        }

        var request = new MovieUpdateDto
        {
            Title = input.Title,
            Year = input.Year,
            Duration = input.Duration,
            ContentRating = input.ContentRating,
            Genres = input.Genres
        };
        return await SaveEditAsync(movie, request, input.Details, cancellationToken);
    }

    private async Task<MovieWriteResult> SaveEditAsync(
        Movie movie, MovieUpdateDto request, MovieDetailsPatchDto? details, CancellationToken cancellationToken)
    {
        if (details?.Budget is < 0 or > MaximumStoredBudget)
        {
            return new(MovieWriteStatus.InvalidBudget,
                BudgetError: "Budget must be nonnegative and fit within the stored decimal range.");
        }

        // Resolve every name before touching the tracked movie so a rejected edit leaves all fields intact.
        var (genres, error) = await ResolveGenresAsync(request.Genres, cancellationToken);
        if (error is not null)
        {
            return new(MovieWriteStatus.InvalidGenres, GenreError: error);
        }

        if (IsDocumentary(genres))
        {
            var finalBudget = details?.Budget ?? movie.Details?.Budget;
            if (finalBudget > DocumentaryBudgetLimit)
            {
                return new(MovieWriteStatus.InvalidBudget, BudgetError: "A documentary budget cannot exceed 1,000,000.");
            }

            if (await work.CastAssignments.CountAsync(movie.Id, cancellationToken) > DocumentaryCastLimit)
            {
                return new(MovieWriteStatus.InvalidGenres,
                    GenreError: $"A documentary can have at most {DocumentaryCastLimit} cast members.");
            }
        }

        // Replace the set by its differences to preserve links the movie already has.
        foreach (var genre in movie.Genres.Where(genre => !genres.Contains(genre)).ToArray())
        {
            movie.Genres.Remove(genre);
        }

        foreach (var genre in genres.Where(genre => !movie.Genres.Contains(genre)))
        {
            movie.Genres.Add(genre);
        }

        // Check the movie version even when the changes only affect genres or details.
        movie.CatalogVersion = Guid.NewGuid();
        movie.Title = request.Title;
        movie.Year = request.Year;
        movie.Duration = request.Duration;
        if (request.TryGetContentRating(out var rating))
        {
            movie.ContentRating = rating;
        }

        if (details is not null)
        {
            if (movie.Details is { } storedDetails)
            {
                storedDetails.Synopsis = details.Synopsis;
                storedDetails.Language = details.Language;
                storedDetails.Budget = details.Budget;
            }
            else
            {
                movie.Details = new MovieDetails
                {
                    Synopsis = details.Synopsis, Language = details.Language, Budget = details.Budget
                };
            }
        }

        try
        {
            await work.CompleteAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException)
        {
            var movieStillExists = await work.Movies.ExistsAsync(movie.Id, cancellationToken);
            return new(movieStillExists ? MovieWriteStatus.Conflict : MovieWriteStatus.Missing);
        }
        catch (DuplicateMovieTitleException)
        {
            return new(MovieWriteStatus.DuplicateTitle);
        }

        return new(MovieWriteStatus.Saved);
    }

    private async Task<string?> ValidateCastAsync(IReadOnlyList<CastEntry> cast, IEnumerable<Genre> genres,
        CancellationToken cancellationToken, HashSet<int>? unassigned = null)
    {
        if (cast.Count == 0)
        {
            return null;
        }

        if (IsDocumentary(genres) && cast.Count > DocumentaryCastLimit)
        {
            return $"A documentary can have at most {DocumentaryCastLimit} cast members.";
        }

        if (cast.Any(member => !IsValidCastEntry(member, unassigned)))
        {
            return "Choose an actor and enter a role of 1 to 200 characters on each cast row.";
        }

        var ids = cast.Select(member => member.ActorId).Distinct().ToArray();
        if (ids.Length != cast.Count)
        {
            return "An actor can appear only once in the cast.";
        }

        return await work.Actors.CountMatchingAsync(ids, cancellationToken) == ids.Length
            ? null
            : "One or more selected actors no longer exist.";
    }

    private static bool IsValidCastEntry(CastEntry? member, HashSet<int>? unassigned)
    {
        if (member is null || member.ActorId <= 0)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(member.Role))
        {
            return unassigned?.Contains(member.ActorId) == true;
        }

        return member.Role.Trim().Length <= 200;
    }

    private static bool IsDocumentary(IEnumerable<Genre> genres) =>
        genres.Any(genre => string.Equals(genre.Name, "Documentary", StringComparison.OrdinalIgnoreCase));

    private async Task<(HashSet<Genre> Genres, string? Error)> ResolveGenresAsync(
        string[]? names, CancellationToken cancellationToken)
    {
        var genres = new HashSet<Genre>();
        if (names is null || names.Length == 0)
        {
            return (genres, "Select at least one genre.");
        }

        // SQL Server applies the same name comparison used by the unique genre index.
        foreach (var name in names.Distinct(StringComparer.Ordinal))
        {
            var trimmed = name?.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.Length > Genre.MaximumNameLength)
            {
                return (genres, $"Genre names must contain 1 to {Genre.MaximumNameLength} characters.");
            }

            var genre = await work.Movies.FindGenreAsync(trimmed, cancellationToken);
            if (genre is null)
            {
                return (genres, $"Genre '{trimmed}' does not exist. Select an existing genre.");
            }

            // Both lookups run in the same scope, so aliases of one row resolve to the same tracked instance.
            genres.Add(genre);
        }

        return (genres, null);
    }

    public async Task<MovieWriteStatus> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var movie = await work.Movies.FindForUpdateAsync(id, cancellationToken);
        if (movie is null)
        {
            return MovieWriteStatus.Missing;
        }

        // SQL Server cascades the delete to details, reviews, cast links, and genre assignments.
        work.Movies.Remove(movie);
        try
        {
            await work.CompleteAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException)
        {
            return await work.Movies.ExistsAsync(id, cancellationToken)
                ? MovieWriteStatus.Conflict
                : MovieWriteStatus.Missing;
        }

        return MovieWriteStatus.Saved;
    }
}
