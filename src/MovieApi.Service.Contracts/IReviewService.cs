using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;

namespace MovieApi.Service.Contracts;

/// <summary>Provides movie review operations.</summary>
public interface IReviewService
{
    Task<List<ReviewDto>?> ListAsync(int movieId, CancellationToken cancellationToken);
    Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken);
    Task<ReviewDto?> CreateAsync(int movieId, ReviewCreateDto request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
