using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;

namespace MovieApi.Repositories;

/// <summary>Persists movie reviews.</summary>
public interface IReviewRepository
{
    /// <summary>Returns null when the movie is missing and an empty list when it has no reviews.</summary>
    Task<List<ReviewDto>?> ListAsync(int movieId, CancellationToken cancellationToken);

    Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>Creates a review or returns null if the parent movie is missing.</summary>
    Task<ReviewDto?> CreateAsync(int movieId, ReviewCreateDto request, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
