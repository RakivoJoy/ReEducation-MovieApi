using System;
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

    /// <summary>Creates a review if the movie has room under the limit for its stored release year.</summary>
    /// <param name="movieId">The movie identifier.</param>
    /// <param name="request">The review to create.</param>
    /// <param name="maximumReviewsForYear">Chooses the limit from the movie's stored release year.</param>
    /// <param name="cancellationToken">Cancels the persistence operations.</param>
    /// <returns>The creation outcome and the review when saved.</returns>
    Task<ReviewCreationResult> CreateAsync(
        int movieId, ReviewCreateDto request, Func<int, int> maximumReviewsForYear, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
