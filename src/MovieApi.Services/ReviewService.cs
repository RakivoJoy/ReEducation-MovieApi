using System;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <summary>
/// Coordinates review operations and determines creation limits using the movie's release year.
/// </summary>
public sealed class ReviewService(IUnitOfWork work, TimeProvider clock) : IReviewService
{
    private const int OrdinaryReviewLimit = 10;
    private const int OlderMovieReviewLimit = 5;
    private const int OlderMovieAgeThreshold = 20;

    public Task<PagedResult<ReviewDto>?> ListAsync(int movieId, PageRequest page, CancellationToken cancellationToken) =>
        work.Reviews.ListAsync(movieId, page, cancellationToken);

    public Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        work.Reviews.FindAsync(id, cancellationToken);

    public Task<ReviewCreationResult> CreateAsync(int movieId, ReviewCreateDto request, CancellationToken cancellationToken)
    {
        var currentYear = clock.GetUtcNow().Year;
        return work.Reviews.CreateAsync(movieId, request,
            releaseYear => currentYear - releaseYear > OlderMovieAgeThreshold ? OlderMovieReviewLimit : OrdinaryReviewLimit,
            cancellationToken);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        work.Reviews.DeleteAsync(id, cancellationToken);
}
