using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MovieApi.Repositories;
using MovieApi.Models;

namespace MovieApi.Data;

/// <summary>
/// Serializes new cast links per movie and preserves roles already assigned.
/// </summary>
public sealed class CastAssignmentRepository(MovieDbContext context) : ICastAssignmentRepository
{
    private const int SqlServerConstraintViolation = 547;
    private const int SqlServerPrimaryKeyViolation = 2627;

    /// <summary>Creates a cast link or fills the null role on an existing link.</summary>
    /// <param name="movieId">The movie identifier.</param>
    /// <param name="actorId">The actor identifier.</param>
    /// <param name="role">The role to assign.</param>
    /// <param name="castLimit">Determines the limit from the movie's current genres.</param>
    /// <param name="cancellationToken">Cancels the database operations.</param>
    /// <returns>The <see cref="CastAssignmentResult"/> describing the outcome.</returns>
    /// <remarks>Constraint failures account for inserts or deletes that race the initial checks.</remarks>
    public async Task<CastAssignmentResult> AssignRoleAsync(
        int movieId, int actorId, string role, Func<IEnumerable<Genre>, int?> castLimit,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var resource = $"MovieApi.AssignCast:{movieId}";
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {resource},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 50009, 'Could not acquire the cast assignment lock.', 1;
            """, cancellationToken);

        var movie = await context.Movies.Include(item => item.Genres)
            .SingleOrDefaultAsync(item => item.Id == movieId, cancellationToken);
        if (movie is null ||
            !await context.Actors.AnyAsync(actor => actor.Id == actorId, cancellationToken))
        {
            return CastAssignmentResult.ResourceMissing;
        }

        var castMember = await context.MovieActors.FindAsync([movieId, actorId], cancellationToken);
        CastAssignmentResult result;
        if (castMember is null)
        {
            if (castLimit(movie.Genres) is int maximum && await CountAsync(movieId, cancellationToken) >= maximum)
            {
                return CastAssignmentResult.LimitReached;
            }

            context.MovieActors.Add(new MovieActor { MovieId = movie.Id, ActorId = actorId, Role = role });
            result = await SaveCastChangeAsync(movie, CastAssignmentResult.Created, cancellationToken);
        }
        else if (castMember.Role is null)
        {
            castMember.Role = role;
            result = await SaveCastChangeAsync(movie, CastAssignmentResult.Updated, cancellationToken);
        }
        else
        {
            return CastAssignmentResult.RoleAlreadyAssigned;
        }

        if (result is CastAssignmentResult.Created or CastAssignmentResult.Updated)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    public Task<int> CountAsync(int movieId, CancellationToken cancellationToken) =>
        context.MovieActors.CountAsync(member => member.MovieId == movieId, cancellationToken);

    private async Task<CastAssignmentResult> SaveCastChangeAsync(
        Movie movie, CastAssignmentResult success, CancellationToken cancellationToken)
    {
        // Both link and role changes invalidate stale movie and cast edits.
        movie.CatalogVersion = Guid.NewGuid();
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await context.Movies.AnyAsync(item => item.Id == movie.Id, cancellationToken)
                ? CastAssignmentResult.MovieChanged
                : CastAssignmentResult.ResourceMissing;
        }
        // Another request can insert the link or delete a parent after the prechecks.
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: SqlServerPrimaryKeyViolation })
        {
            return CastAssignmentResult.RoleAlreadyAssigned;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: SqlServerConstraintViolation })
        {
            return CastAssignmentResult.ResourceMissing;
        }

        return success;
    }
}
