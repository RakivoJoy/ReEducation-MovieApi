using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MovieApi.Repositories;

namespace MovieApi.Data;

/// <summary>Shares a single EF Core context across repositories and saves their staged changes.</summary>
public sealed class UnitOfWork(
    MovieDbContext context,
    IMovieRepository movies,
    IActorRepository actors,
    IReviewRepository reviews,
    ICastAssignmentRepository castAssignments) : IUnitOfWork
{
    private const int SqlServerDuplicateIndexKey = 2601;

    public IMovieRepository Movies => movies;
    public IActorRepository Actors => actors;
    public IReviewRepository Reviews => reviews;
    public ICastAssignmentRepository CastAssignments => castAssignments;

    public async Task CompleteAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new PersistenceConcurrencyException("A staged write conflicted with a concurrent database change.", exception);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2627 } sqlException
            && sqlException.Message.Contains("PK_MovieActor", StringComparison.Ordinal))
        {
            throw new PersistenceConcurrencyException("A cast link was added by another request.", exception);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 547 } sqlException
            && sqlException.Message.Contains("FK_MovieActor_Actors_ActorId", StringComparison.Ordinal))
        {
            throw new CastActorMissingException("A selected actor no longer exists.", exception);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: SqlServerDuplicateIndexKey } sqlException
            && sqlException.Message.Contains($"'{MovieDbContext.UniqueMovieTitleIndex}'", StringComparison.Ordinal))
        {
            throw new DuplicateMovieTitleException("A movie with this title already exists.", exception);
        }
    }
}
