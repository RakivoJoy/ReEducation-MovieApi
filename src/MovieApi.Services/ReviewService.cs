using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <summary>Coordinates review operations and supplies the ordinary movie review limit.</summary>
public sealed class ReviewService(IUnitOfWork work) : IReviewService
{
    private const int OrdinaryReviewLimit = 10;

    public Task<PagedResult<ReviewDto>?> ListAsync(int movieId, PageRequest page, CancellationToken cancellationToken) =>
        work.Reviews.ListAsync(movieId, page, cancellationToken);

    public Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        work.Reviews.FindAsync(id, cancellationToken);

    public Task<ReviewCreationResult> CreateAsync(int movieId, ReviewCreateDto request, CancellationToken cancellationToken) =>
        work.Reviews.CreateAsync(movieId, request, OrdinaryReviewLimit, cancellationToken);

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        work.Reviews.DeleteAsync(id, cancellationToken);
}
