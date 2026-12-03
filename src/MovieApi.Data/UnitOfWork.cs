using System.Threading;
using System.Threading.Tasks;
using MovieApi.Repositories;

namespace MovieApi.Data;

/// <inheritdoc />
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

    public Task CompleteAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}
