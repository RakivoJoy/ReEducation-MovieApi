using System.Threading;
using System.Threading.Tasks;

namespace MovieApi.Repositories;

/// <summary>Provides repositories in a shared persistence scope and saves staged changes.</summary>
public interface IUnitOfWork
{
    IMovieRepository Movies { get; }
    IActorRepository Actors { get; }
    IReviewRepository Reviews { get; }
    ICastAssignmentRepository CastAssignments { get; }

    /// <summary>Saves staged changes from the current scope.</summary>
    Task CompleteAsync(CancellationToken cancellationToken);
}
