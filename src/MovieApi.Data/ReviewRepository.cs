using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;

namespace MovieApi.Data;

/// <summary>Persists reviews and handles the case where a movie is deleted during review creation.</summary>
public sealed class ReviewRepository(MovieDbContext context) : IReviewRepository
{
    private const int SqlServerConstraintViolation = 547;

    public async Task<PagedResult<ReviewDto>?> ListAsync(int movieId, PageRequest page, CancellationToken cancellationToken)
    {
        var result = await context.Reviews.Where(review => review.MovieId == movieId)
            .OrderBy(review => review.Id)
            .Select(review => new ReviewDto(review.Id, review.ReviewerName, review.Comment, review.Rating))
            .ToPageAsync(page, cancellationToken);

        // A nonzero count already establishes that the parent exists, even beyond the last page.
        return result.TotalItems == 0 && !await MovieExistsAsync(movieId, cancellationToken) ? null : result;
    }

    public Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken)
    {
        return context.Reviews.Where(review => review.Id == id)
            .Select(review => new ReviewDto(review.Id, review.ReviewerName, review.Comment, review.Rating))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ReviewCreationResult> CreateAsync(
        int movieId, ReviewCreateDto request, CancellationToken cancellationToken)
    {
        if (!await MovieExistsAsync(movieId, cancellationToken))
        {
            return new(ReviewCreationStatus.MissingMovie);
        }

        var review = new Review
        {
            MovieId = movieId,
            ReviewerName = request.ReviewerName,
            Comment = request.Comment,
            Rating = request.Rating
        };
        context.Reviews.Add(review);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: SqlServerConstraintViolation })
        {
            // SQL Server uses error 547 for both the movie foreign key and constraints such as the rating check.
            if (await MovieExistsAsync(movieId, cancellationToken))
            {
                throw;
            }

            return new(ReviewCreationStatus.MissingMovie);
        }

        return new(ReviewCreationStatus.Created,
            new ReviewDto(review.Id, review.ReviewerName, review.Comment, review.Rating));
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        await context.Reviews.Where(review => review.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    private Task<bool> MovieExistsAsync(int movieId, CancellationToken cancellationToken) =>
        context.Movies.AnyAsync(movie => movie.Id == movieId, cancellationToken);
}
