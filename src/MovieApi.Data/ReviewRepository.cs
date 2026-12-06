using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;

namespace MovieApi.Data;

/// <summary>Persists reviews and serializes review creation for each movie.</summary>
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
        int movieId, ReviewCreateDto request, Func<int, int> maximumReviewsForYear, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var lockResource = $"MovieApi.CreateReview:{movieId}";

        // The lock spans the count and insert across requests and application instances.
        // SQL Server releases the per-movie lock when the transaction commits or rolls back.
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {lockResource},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 50008, 'Could not acquire the review creation lock.', 1;
            """, cancellationToken);

        var releaseYear = await context.Movies.Where(movie => movie.Id == movieId)
            .Select(movie => (int?)movie.Year)
            .SingleOrDefaultAsync(cancellationToken);
        if (releaseYear is null)
        {
            return new(ReviewCreationStatus.MissingMovie);
        }

        var existingReviews = await context.Reviews.CountAsync(review => review.MovieId == movieId, cancellationToken);
        if (existingReviews >= maximumReviewsForYear(releaseYear.Value))
        {
            return new(ReviewCreationStatus.LimitReached);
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

        await transaction.CommitAsync(cancellationToken);
        return new(ReviewCreationStatus.Created,
            new ReviewDto(review.Id, review.ReviewerName, review.Comment, review.Rating));
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        await context.Reviews.Where(review => review.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    private Task<bool> MovieExistsAsync(int movieId, CancellationToken cancellationToken) =>
        context.Movies.AnyAsync(movie => movie.Id == movieId, cancellationToken);
}
