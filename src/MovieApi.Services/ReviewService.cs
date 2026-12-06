using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;

namespace MovieApi.Services;

/// <summary>Delegates review queries, creation, and deletion to the review repository.</summary>
public sealed class ReviewService(IUnitOfWork work) : IReviewService
{
    public Task<List<ReviewDto>?> ListAsync(int movieId, CancellationToken cancellationToken) =>
        work.Reviews.ListAsync(movieId, cancellationToken);

    public Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken) =>
        work.Reviews.FindAsync(id, cancellationToken);

    public Task<ReviewDto?> CreateAsync(int movieId, ReviewCreateDto request, CancellationToken cancellationToken) =>
        work.Reviews.CreateAsync(movieId, request, cancellationToken);

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        work.Reviews.DeleteAsync(id, cancellationToken);
}
