using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Models;

namespace MovieApi.Repositories;

/// <summary>Reads the movie catalog and stages changes in the current unit of work.</summary>
public interface IMovieRepository
{
    Task<PagedResult<MovieDto>> ListAsync(string? genre, int? year, string? actor, PageRequest page,
        CancellationToken cancellationToken);
    Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken);
    Task<MovieDetailDto?> FindDetailAsync(int id, CancellationToken cancellationToken);

    Task<(List<Movie> Items, int Total)> ReadPageAsync(string? title, int startIndex, int? count,
        Func<IQueryable<Movie>, IOrderedQueryable<Movie>> sort, CancellationToken cancellationToken);

    Task<string[]> ListGenreNamesAsync(CancellationToken cancellationToken);
    Task<Genre?> FindGenreAsync(string name, CancellationToken cancellationToken);

    /// <summary>Returns a tracked movie with its current details and genre assignments for editing.</summary>
    ValueTask<Movie?> FindForUpdateAsync(int id, CancellationToken cancellationToken);

    Task<Movie?> FindWithCastForUpdateAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    void Add(Movie movie);
    void Remove(Movie movie);
}
