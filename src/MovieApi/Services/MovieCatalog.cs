using Microsoft.EntityFrameworkCore;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;

namespace MovieApi.Services;

/// <summary>Provides movie catalog operations for API and Razor component requests.</summary>
public sealed class MovieCatalog(MovieDbContext context)
{
    internal async Task<MovieDto> CreateAsync(MovieCreateDto input, CancellationToken cancellationToken)
    {
        var movie = new Movie
        {
            Title = input.Title,
            Year = input.Year,
            Genre = input.Genre,
            Duration = input.Duration,
            ContentRating = input.ContentRating
        };
        context.Movies.Add(movie);
        await context.SaveChangesAsync(cancellationToken);
        return new MovieDto(movie.Id, movie.Title, movie.Year, movie.Genre, movie.Duration)
        {
            ContentRating = movie.ContentRating
        };
    }

    internal async Task<List<MovieDto>> ListAsync(
        string? genre, int? year, string? actor, CancellationToken cancellationToken, string? title = null)
    {
        var movies = FilterByTitle(context.Movies, title);
        if (!string.IsNullOrWhiteSpace(genre))
        {
            movies = movies.Where(movie => movie.Genre == genre);
        }

        if (year.HasValue)
        {
            movies = movies.Where(movie => movie.Year == year.Value);
        }

        if (!string.IsNullOrWhiteSpace(actor))
        {
            movies = movies.Where(movie => movie.Actors.Any(castActor => castActor.Name == actor));
        }

        return await ProjectSummaries(movies.OrderBy(movie => movie.Title).ThenBy(movie => movie.Id))
            .ToListAsync(cancellationToken);
    }

    internal static IQueryable<MovieDto> ProjectSummaries(IQueryable<Movie> movies) =>
        movies.Select(movie => new MovieDto(movie.Id, movie.Title, movie.Year, movie.Genre, movie.Duration)
        {
            ContentRating = movie.ContentRating
        });

    internal static IQueryable<Movie> FilterByTitle(IQueryable<Movie> movies, string? title)
    {
        var term = title?.Trim();
        // Keep the predicate in the query so SQL Server applies it before returning rows.
        return string.IsNullOrEmpty(term) ? movies : movies.Where(movie => movie.Title.Contains(term));
    }

    internal async Task<MovieDetailDto?> FindDetailAsync(int id, CancellationToken cancellationToken)
    {
        // Separate collection queries avoid returning a row for every review and cast entry combination.
        var movieDetail = await context.Movies
            .Where(movie => movie.Id == id)
            .AsSplitQuery()
            .Select(movie => new MovieDetailDto(
                movie.Id,
                movie.Title,
                movie.Year,
                movie.Genre,
                movie.Duration,
                movie.Details == null
                    ? null
                    : new MovieDetailsDto(
                        movie.Details.Id,
                        movie.Details.Synopsis,
                        movie.Details.Language,
                        movie.Details.Budget),
                movie.Reviews
                    .OrderBy(review => review.Id)
                    .Select(review => new ReviewDto(review.Id, review.ReviewerName, review.Comment, review.Rating))
                    .ToList(),
                movie.Cast
                    .OrderBy(castMember => castMember.ActorId)
                    .Select(castMember => new MovieCastMemberDto(
                        castMember.ActorId,
                        castMember.Actor.Name,
                        castMember.Actor.BirthYear)
                    {
                        Role = castMember.Role
                    })
                    .ToList())
            {
                ContentRating = movie.ContentRating
            })
            .SingleOrDefaultAsync(cancellationToken);
        return movieDetail;
    }

    internal Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken) =>
        ProjectSummaries(context.Movies.Where(movie => movie.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    internal async Task<bool> UpdateAsync(int id, MovieUpdateDto request, CancellationToken cancellationToken)
    {
        var movie = await context.Movies.FindAsync([id], cancellationToken);
        if (movie is null)
        {
            return false;
        }

        movie.Title = request.Title;
        movie.Year = request.Year;
        movie.Genre = request.Genre;
        movie.Duration = request.Duration;
        if (request.HasContentRating)
        {
            movie.ContentRating = request.ContentRating;
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent delete makes the resource missing. Other concurrency failures still surface.
            var movieStillExists = await context.Movies.AnyAsync(candidate => candidate.Id == id, cancellationToken);
            if (movieStillExists)
            {
                throw;
            }

            return false;
        }

        return true;
    }

    internal async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var movie = await context.Movies.FindAsync([id], cancellationToken);
        if (movie is null)
        {
            return false;
        }

        // SQL Server cascades the delete to details, reviews, and cast links.
        context.Movies.Remove(movie);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent delete can remove the row after lookup but before this save.
            return false;
        }

        return true;
    }
}
