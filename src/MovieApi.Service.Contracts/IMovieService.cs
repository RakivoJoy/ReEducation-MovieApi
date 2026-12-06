using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;

namespace MovieApi.Service.Contracts;

/// <summary>Provides movie catalog and cast operations.</summary>
public interface IMovieService
{
    Task<PagedResult<MovieDto>> ListAsync(string? genre, int? year, string? actor, PageRequest page,
        CancellationToken cancellationToken);
    Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken);
    Task<MovieDetailDto?> FindDetailAsync(int id, CancellationToken cancellationToken);
    Task<string[]> ListGenreNamesAsync(CancellationToken cancellationToken);
    Task<MovieWriteResult> CreateAsync(MovieCreateDto input, CancellationToken cancellationToken);
    Task<MovieWriteResult> UpdateAsync(int id, MovieUpdateDto request, CancellationToken cancellationToken);
    Task<MovieWriteStatus> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<CastAssignmentResult> AssignRoleAsync(int movieId, int actorId, string role, CancellationToken cancellationToken);

    Task<(List<Movie> Items, int Total)> ReadPageAsync(string? title, int startIndex, int? count,
        Func<IQueryable<Movie>, IOrderedQueryable<Movie>> sort, CancellationToken cancellationToken);
}
