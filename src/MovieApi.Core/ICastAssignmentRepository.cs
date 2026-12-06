using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.Models;

namespace MovieApi.Repositories;

/// <summary>Describes the outcome of assigning a role to a movie cast member.</summary>
public enum CastAssignmentResult
{
    /// <summary>A new movie-actor link was created with the requested role.</summary>
    Created,
    /// <summary>The role was set on an existing link whose role was null.</summary>
    Updated,
    /// <summary>The movie, actor, or previously observed link no longer exists.</summary>
    ResourceMissing,
    /// <summary>The link already has a role, including when another request assigns it first.</summary>
    RoleAlreadyAssigned,
    /// <summary>A new link would exceed the cast size limit.</summary>
    LimitReached,
    /// <summary>The movie changed while checking cast assignment rules.</summary>
    MovieChanged
}

/// <summary>Persists cast assignments while preserving roles already assigned.</summary>
public interface ICastAssignmentRepository
{
    Task<CastAssignmentResult> AssignRoleAsync(int movieId, int actorId, string role,
        Func<IEnumerable<Genre>, int?> castLimit, CancellationToken cancellationToken);

    Task<int> CountAsync(int movieId, CancellationToken cancellationToken);
}
