using System.Threading;
using System.Threading.Tasks;
using MovieApi.DTOs;
using MovieApi.Repositories;

namespace MovieApi.Service.Contracts;

/// <summary>Provides movie review operations.</summary>
public interface IReviewService
{
    Task<PagedResult<ReviewDto>?> ListAsync(int movieId, PageRequest page, CancellationToken cancellationToken);
    Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken);
    Task<ReviewCreationResult> CreateAsync(int movieId, ReviewCreateDto request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
