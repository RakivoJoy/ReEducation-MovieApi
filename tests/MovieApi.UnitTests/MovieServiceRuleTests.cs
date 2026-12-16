using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;
using MovieApi.Services;
using Xunit;

namespace MovieApi.UnitTests;

/// <summary>
/// Exercises the review and cast policies without an HTTP host or a database.
/// </summary>
public class MovieServiceRuleTests
{
    [Theory]
    [InlineData(2006, 9, ReviewCreationStatus.Created)]
    [InlineData(2006, 10, ReviewCreationStatus.LimitReached)]
    [InlineData(2005, 4, ReviewCreationStatus.Created)]
    [InlineData(2005, 5, ReviewCreationStatus.LimitReached)]
    [InlineData(2005, 9, ReviewCreationStatus.LimitReached)]
    public async Task ReviewServiceAppliesTheLimitForTheStoredReleaseYear(
        int releaseYear, int existingReviews, ReviewCreationStatus expected)
    {
        // Arrange
        var catalog = new InMemoryCatalog(releaseYear, existingReviews);
        var service = new ReviewService(catalog, new ReviewClock());
        var request = new ReviewCreateDto { ReviewerName = "Sam", Comment = "Review", Rating = 4 };

        // Act
        var result = await service.CreateAsync(1, request, CancellationToken.None);

        // Assert
        Assert.Equal(expected, result.Status);
        var expectedCount = expected == ReviewCreationStatus.Created ? existingReviews + 1 : existingReviews;
        Assert.Equal(expectedCount, catalog.ReviewCount);
    }

    [Theory]
    [InlineData(true, 9, CastAssignmentResult.Created)]
    [InlineData(true, 10, CastAssignmentResult.LimitReached)]
    [InlineData(false, 10, CastAssignmentResult.Created)]
    public async Task MovieServiceAppliesTheCastLimitWhenAnyAssignedGenreIsDocumentary(
        bool documentary, int castSize, CastAssignmentResult expected)
    {
        // Arrange
        var catalog = new InMemoryCatalog(castSize: castSize)
        {
            Genres = [new Genre { Name = "Drama" }, new Genre { Name = documentary ? "Documentary" : "Mystery" }]
        };
        var service = new MovieCatalog(catalog, NullLogger<MovieCatalog>.Instance);

        // Act
        var result = await service.AssignRoleAsync(1, 2, "Narrator", CancellationToken.None);

        // Assert
        Assert.Equal(expected, result);
        var expectedCount = expected == CastAssignmentResult.Created ? castSize + 1 : castSize;
        Assert.Equal(expectedCount, catalog.CastCount);
    }

    /// <summary>
    /// Fixes the current UTC year for tests around the age boundary.
    /// </summary>
    private sealed class ReviewClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }

    /// <summary>
    /// Provides a movie snapshot and applies the service's limits to its in-memory counts.
    /// </summary>
    private sealed class InMemoryCatalog(int releaseYear = 2026, int reviewCount = 0, int castSize = 0)
        : IUnitOfWork, IReviewRepository, ICastAssignmentRepository
    {
        public Genre[] Genres { get; init; } = [];
        public int ReviewCount { get; private set; } = reviewCount;
        public int CastCount { get; private set; } = castSize;

        public IReviewRepository Reviews => this;
        public ICastAssignmentRepository CastAssignments => this;
        public IMovieRepository Movies => throw new NotSupportedException();
        public IActorRepository Actors => throw new NotSupportedException();

        public Task<ReviewCreationResult> CreateAsync(
            int movieId, ReviewCreateDto request, Func<int, int> maximumReviewsForYear, CancellationToken cancellationToken)
        {
            if (ReviewCount >= maximumReviewsForYear(releaseYear))
            {
                return Task.FromResult(new ReviewCreationResult(ReviewCreationStatus.LimitReached));
            }

            ReviewCount++;
            var review = new ReviewDto(ReviewCount, request.ReviewerName, request.Comment, request.Rating);
            return Task.FromResult(new ReviewCreationResult(ReviewCreationStatus.Created, review));
        }

        public Task<CastAssignmentResult> AssignRoleAsync(int movieId, int actorId, string role,
            Func<IEnumerable<Genre>, int?> castLimit, CancellationToken cancellationToken)
        {
            if (CastCount >= castLimit(Genres))
            {
                return Task.FromResult(CastAssignmentResult.LimitReached);
            }

            CastCount++;
            return Task.FromResult(CastAssignmentResult.Created);
        }

        public Task CompleteAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(int movieId, CancellationToken cancellationToken) => Task.FromResult(CastCount);
        public Task<PagedResult<ReviewDto>?> ListAsync(int movieId, PageRequest page, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<ReviewDto?> FindAsync(int id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
