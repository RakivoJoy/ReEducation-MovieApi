using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MovieApi.Repositories;
using MovieApi.DTOs;
using MovieApi.Models;

namespace MovieApi.Data;

/// <summary>
/// Queries the movie catalog and stages movie additions and removals in the scoped context.
/// </summary>
public sealed partial class MovieRepository(MovieDbContext context, ILogger<MovieRepository> logger) : IMovieRepository
{
    [LoggerMessage(1, LogLevel.Trace, "Movie filters applied: genre {GenreApplied}, year {YearApplied}, actor {ActorApplied}")]
    private partial void LogFilters(bool genreApplied, bool yearApplied, bool actorApplied);

    public Task<PagedResult<MovieDto>> ListAsync(
        string? genre, int? year, string? actor, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<Movie> movies = context.Movies;
        var genreApplied = false;
        var actorApplied = !string.IsNullOrWhiteSpace(actor);
        if (!string.IsNullOrWhiteSpace(genre))
        {
            genreApplied = true;
            var genreName = genre.Trim();
            // Any becomes EXISTS in SQL, so a movie still contributes only one row to the page and count.
            movies = movies.Where(movie => movie.Genres.Any(item => item.Name == genreName));
        }

        if (year.HasValue)
        {
            movies = movies.Where(movie => movie.Year == year.Value);
        }

        if (actorApplied)
        {
            movies = movies.Where(movie => movie.Actors.Any(castActor => castActor.Name == actor));
        }

        LogFilters(genreApplied, year.HasValue, actorApplied);

        // A unique final sort key keeps tied titles in the same order across page requests.
        return ProjectSummaries(movies.OrderBy(movie => movie.Title).ThenBy(movie => movie.Id))
            .ToPageAsync(page, cancellationToken);
    }

    private static IQueryable<MovieDto> ProjectSummaries(IQueryable<Movie> movies) =>
        movies.Select(movie => new MovieDto(movie.Id, movie.Title, movie.Year,
            movie.Genres.OrderBy(genre => genre.Name).Select(genre => genre.Name).ToArray(), movie.Duration)
        {
            ContentRating = movie.ContentRating
        });

    public Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken) =>
        ProjectSummaries(context.Movies.Where(movie => movie.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<MovieDetailDto?> FindDetailAsync(int id, CancellationToken cancellationToken)
    {
        // Separate collection queries avoid returning a row for every review and cast entry combination.
        var movieDetail = await context.Movies
            .Where(movie => movie.Id == id)
            .AsSplitQuery()
            .Select(movie => new MovieDetailDto(
                movie.Id,
                movie.Title,
                movie.Year,
                movie.Genres.OrderBy(genre => genre.Name).Select(genre => genre.Name).ToArray(),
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

    public async Task<(List<Movie> Items, int Total)> ReadPageAsync(
        string? title, int startIndex, int? count,
        Func<IQueryable<Movie>, IOrderedQueryable<Movie>> sort, CancellationToken cancellationToken)
    {
        var query = FilterByTitle(context.Movies.AsNoTracking(), title);
        var total = await query.CountAsync(cancellationToken);
        // Keep movies with equal sort values in a stable order across pages.
        var page = sort(query).ThenBy(movie => movie.Id).Skip(startIndex);
        if (count.HasValue)
        {
            page = page.Take(count.Value);
        }

        return (await page.Include(movie => movie.Genres).AsSplitQuery().ToListAsync(cancellationToken), total);
    }

    public Task<string[]> ListGenreNamesAsync(CancellationToken cancellationToken) =>
        context.Genres.OrderBy(genre => genre.Name).Select(genre => genre.Name).ToArrayAsync(cancellationToken);

    public Task<Genre?> FindGenreAsync(string name, CancellationToken cancellationToken) =>
        context.Genres.SingleOrDefaultAsync(genre => genre.Name == name, cancellationToken);

    public async ValueTask<Movie?> FindForUpdateAsync(int id, CancellationToken cancellationToken) =>
        await context.Movies.Include(movie => movie.Genres).Include(movie => movie.Details)
            .SingleOrDefaultAsync(movie => movie.Id == id, cancellationToken);

    public Task<Movie?> FindWithCastForUpdateAsync(int id, CancellationToken cancellationToken) =>
        context.Movies.Include(movie => movie.Genres).Include(movie => movie.Cast)
            .SingleOrDefaultAsync(movie => movie.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        context.Movies.AnyAsync(movie => movie.Id == id, cancellationToken);

    public void Add(Movie movie) => context.Movies.Add(movie);

    public void Remove(Movie movie) => context.Movies.Remove(movie);

    private static IQueryable<Movie> FilterByTitle(IQueryable<Movie> movies, string? title)
    {
        var term = title?.Trim();
        // Keep the predicate in the query so SQL Server applies it before returning rows.
        return string.IsNullOrEmpty(term) ? movies : movies.Where(movie => movie.Title.Contains(term));
    }
}
