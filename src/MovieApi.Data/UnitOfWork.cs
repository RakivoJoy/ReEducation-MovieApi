using System.Threading;
using System.Threading.Tasks;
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
    }
}
