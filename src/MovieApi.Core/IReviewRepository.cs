using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;

namespace MovieApi.Repositories;

/// <summary>Persists movie reviews.</summary>
public interface IReviewRepository
{
    /// <summary>Returns null when the movie is missing and an empty page when it has no reviews.</summary>
    Task<PagedResult<ReviewDto>?> ListAsync(int movieId, PageRequest page, CancellationToken cancellationToken);

    Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>Creates a review and reports whether the parent movie was found.</summary>
    Task<ReviewCreationResult> CreateAsync(int movieId, ReviewCreateDto request, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
