using Microsoft.EntityFrameworkCore;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;

namespace MovieApi.Services;

/// <summary>Reads the movie catalog for API and Razor component requests.</summary>
public sealed class MovieCatalog(MovieDbContext context)
{
    internal async Task<List<MovieDto>> ListAsync(
        string? genre, int? year, string? actor, CancellationToken cancellationToken)
    {
        IQueryable<Movie> movies = context.Movies;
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

        return await movies
            .OrderBy(movie => movie.Title)
            .ThenBy(movie => movie.Id)
            .Select(movie => new MovieDto(movie.Id, movie.Title, movie.Year, movie.Genre, movie.Duration))
            .ToListAsync(cancellationToken);
    }
}
