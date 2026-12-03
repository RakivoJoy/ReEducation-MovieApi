using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;

namespace MovieApi.Services;

/// <summary>Provides movie catalog write operations for API and Razor component requests.</summary>
public sealed class MovieCatalog(MovieDbContext context, IMovieRepository movies)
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
        movies.Add(movie);
        await context.SaveChangesAsync(cancellationToken);
        return new MovieDto(movie.Id, movie.Title, movie.Year, movie.Genre, movie.Duration)
        {
            ContentRating = movie.ContentRating
        };
    }

    internal async Task<bool> UpdateAsync(int id, MovieUpdateDto request, CancellationToken cancellationToken)
    {
        var movie = await movies.FindForUpdateAsync(id, cancellationToken);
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
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent delete makes the resource missing. Other concurrency failures still surface.
            var movieStillExists = await movies.ExistsAsync(id, cancellationToken);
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
        var movie = await movies.FindForUpdateAsync(id, cancellationToken);
        if (movie is null)
        {
            return false;
        }

        // SQL Server cascades the delete to details, reviews, and cast links.
        movies.Remove(movie);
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
