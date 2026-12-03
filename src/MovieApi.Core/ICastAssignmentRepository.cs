using System.Threading;
using System.Threading.Tasks;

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
    RoleAlreadyAssigned
}

/// <summary>Persists cast assignments while preserving roles already assigned.</summary>
public interface ICastAssignmentRepository
{
    Task<CastAssignmentResult> AssignRoleAsync(int movieId, int actorId, string role, CancellationToken cancellationToken);
}
