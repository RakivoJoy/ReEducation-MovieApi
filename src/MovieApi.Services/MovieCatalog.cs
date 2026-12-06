using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <summary>Coordinates movie catalog queries, movie changes, and cast assignments through the unit of work.</summary>
public sealed class MovieCatalog(IUnitOfWork work) : IMovieService
{
    public Task<PagedResult<MovieDto>> ListAsync(string? genre, int? year, string? actor, PageRequest page,
        CancellationToken cancellationToken) => work.Movies.ListAsync(genre, year, actor, page, cancellationToken);

    public Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken) =>
        work.Movies.FindSummaryAsync(id, cancellationToken);

    public Task<MovieDetailDto?> FindDetailAsync(int id, CancellationToken cancellationToken) =>
        work.Movies.FindDetailAsync(id, cancellationToken);

    public Task<CastAssignmentResult> AssignRoleAsync(
        int movieId, int actorId, string role, CancellationToken cancellationToken) =>
        work.CastAssignments.AssignRoleAsync(movieId, actorId, role, cancellationToken);

    public Task<(List<Movie> Items, int Total)> ReadPageAsync(string? title, int startIndex, int? count,
        Func<IQueryable<Movie>, IOrderedQueryable<Movie>> sort, CancellationToken cancellationToken) =>
        work.Movies.ReadPageAsync(title, startIndex, count, sort, cancellationToken);

    public async Task<MovieDto> CreateAsync(MovieCreateDto input, CancellationToken cancellationToken)
    {
        var movie = new Movie
        {
            Title = input.Title,
            Year = input.Year,
            Genre = input.Genre,
            Duration = input.Duration,
            ContentRating = input.ContentRating
        };
        work.Movies.Add(movie);
        await work.CompleteAsync(cancellationToken);
        return new MovieDto(movie.Id, movie.Title, movie.Year, movie.Genre, movie.Duration)
        {
            ContentRating = movie.ContentRating
        };
    }

    public async Task<bool> UpdateAsync(int id, MovieUpdateDto request, CancellationToken cancellationToken)
    {
        var movie = await work.Movies.FindForUpdateAsync(id, cancellationToken);
        if (movie is null)
        {
            return false;
        }

        movie.Title = request.Title;
        movie.Year = request.Year;
        movie.Genre = request.Genre;
        movie.Duration = request.Duration;
        if (request.TryGetContentRating(out var rating))
        {
            movie.ContentRating = rating;
        }

        try
        {
            await work.CompleteAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException)
        {
            // A concurrent delete makes the resource missing. Other concurrency failures still surface.
            var movieStillExists = await work.Movies.ExistsAsync(id, cancellationToken);
            if (movieStillExists)
            {
                throw;
            }

            return false;
        }

        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var movie = await work.Movies.FindForUpdateAsync(id, cancellationToken);
        if (movie is null)
        {
            return false;
        }

        // SQL Server cascades the delete to details, reviews, and cast links.
        work.Movies.Remove(movie);
        try
        {
            await work.CompleteAsync(cancellationToken);
        }
        catch (PersistenceConcurrencyException)
        {
            // A concurrent delete can remove the row after lookup but before this save.
            return false;
        }

        return true;
    }
}
