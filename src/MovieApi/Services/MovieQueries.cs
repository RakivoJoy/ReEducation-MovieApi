using Microsoft.EntityFrameworkCore;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;

namespace MovieApi.Services;

/// <summary>Reads movie catalog summaries and details.</summary>
public sealed class MovieQueries(MovieDbContext context)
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

        return await ProjectSummaries(movies.OrderBy(movie => movie.Title).ThenBy(movie => movie.Id))
            .ToListAsync(cancellationToken);
    }

    internal static IQueryable<MovieDto> ProjectSummaries(IQueryable<Movie> movies) =>
        movies.Select(movie => new MovieDto(movie.Id, movie.Title, movie.Year, movie.Genre, movie.Duration)
        {
            ContentRating = movie.ContentRating
        });

    internal Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken) =>
        ProjectSummaries(context.Movies.Where(movie => movie.Id == id))
            .SingleOrDefaultAsync(cancellationToken);
}
