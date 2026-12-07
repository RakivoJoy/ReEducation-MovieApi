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
    Task<ActorDto[]> ListCastActorsAsync(CancellationToken cancellationToken);
    Task<CastEditState?> FindCastForEditAsync(int id, CancellationToken cancellationToken);
    Task<MovieWriteResult> UpdateCastAsync(int id, Guid version, IReadOnlyList<CastEntry> cast,
        CancellationToken cancellationToken);
    Task<MovieWriteResult> CreateWithCastAsync(MovieCreateDto input, IReadOnlyList<CastEntry> cast,
        CancellationToken cancellationToken);
    Task<MovieWriteResult> CreateAsync(MovieCreateDto input, CancellationToken cancellationToken);
    Task<MovieWriteResult> UpdateAsync(int id, MovieUpdateDto request, CancellationToken cancellationToken);
    /// <summary>Updates a movie and its details if the supplied edit succeeds on a detached model.</summary>
    /// <param name="id">The movie identifier.</param>
    /// <param name="applyChanges">Applies and validates the requested changes, returning false on failure.</param>
    /// <param name="cancellationToken">Cancels the catalog operations.</param>
    /// <returns>The outcome of the edit or save.</returns>
    Task<MovieWriteResult> PatchAsync(int id, Func<MoviePatchDto, bool> applyChanges, CancellationToken cancellationToken);
    Task<MovieWriteStatus> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<CastAssignmentResult> AssignRoleAsync(int movieId, int actorId, string role, CancellationToken cancellationToken);

    Task<(List<Movie> Items, int Total)> ReadPageAsync(string? title, int startIndex, int? count,
        Func<IQueryable<Movie>, IOrderedQueryable<Movie>> sort, CancellationToken cancellationToken);
}
