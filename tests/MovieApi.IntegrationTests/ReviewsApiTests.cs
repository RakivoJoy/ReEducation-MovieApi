using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies review endpoints and review persistence against SQL Server.</summary>
public class ReviewsApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ReviewCanBeCreatedListedAndDeleted()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var reviewsRoute = $"{MoviesRoute}/{movie.Id}/reviews";
        var request = new { ReviewerName = "Robin", Comment = "Engaging", Rating = 4 };

        // Act
        using var missingMovie = await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id + 1}/reviews", request);
        using var created = await client.PostAsJsonAsync(reviewsRoute, request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location;
        Assert.NotNull(location);
        var review = await client.GetFromJsonAsync<ReviewDto>(location);
        var reviews = await client.GetFromJsonAsync<ReviewDto[]>(reviewsRoute);
        using var deleted = await client.DeleteAsync(location);
        using var missingReview = await client.GetAsync(location);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, missingMovie.StatusCode);
        Assert.Equal(4, review?.Rating);
        Assert.Contains(review!, reviews!);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingReview.StatusCode);
    }

    [Fact]
    public async Task GetReviewsDistinguishesAnEmptyCollectionFromAMissingMovie()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        await using var database = testDatabase.CreateContext();
        var movie = new Movie { Title = "Arrival", Year = 2016, Genres = { await FindGenreAsync(database, "Science fiction") }, Duration = 116 };
        database.Movies.Add(movie);
        await database.SaveChangesAsync();

        // Act
        var reviews = await client.GetFromJsonAsync<ReviewDto[]>($"{MoviesRoute}/{movie.Id}/reviews");
        using var missing = await client.GetAsync($"{MoviesRoute}/{movie.Id + 1}/reviews");

        // Assert
        Assert.NotNull(reviews);
        Assert.Empty(reviews);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task ReviewCreationAcceptsBothInclusiveRatingBoundaries(int rating)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var request = new ReviewCreateDto { ReviewerName = "Boundary review", Comment = "Review", Rating = rating };

        using var response = await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id}/reviews", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var persisted = await client.GetFromJsonAsync<ReviewDto>(response.Headers.Location);
        Assert.Equal(rating, persisted?.Rating);
    }

    [Fact]
    public async Task TenthReviewIsCreatedAndEleventhReturnsConflict()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movieId = await SeedNineReviewsAsync(app, testDatabase);
        var route = $"{MoviesRoute}/{movieId}/reviews";
        var request = new ReviewCreateDto { ReviewerName = "Next reviewer", Comment = "Review", Rating = 4 };

        using var tenth = await client.PostAsJsonAsync(route, request);
        using var eleventh = await client.PostAsJsonAsync(route,
            new ReviewCreateDto { ReviewerName = "Extra reviewer", Comment = "Review", Rating = 4 });

        Assert.Equal(HttpStatusCode.Created, tenth.StatusCode);
        Assert.NotNull(tenth.Headers.Location);
        Assert.Equal(HttpStatusCode.Conflict, eleventh.StatusCode);
        Assert.Equal("application/problem+json", eleventh.Content.Headers.ContentType?.MediaType);
        var problem = await eleventh.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(409, problem.GetProperty("status").GetInt32());
        await using var database = testDatabase.CreateContext();
        Assert.Equal(10, await database.Reviews.CountAsync(review => review.MovieId == movieId));
    }

    [Fact]
    public async Task ConcurrentCreatesCompeteForTheLastReviewSlot()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        var movieId = await SeedNineReviewsAsync(app, testDatabase);
        var firstAtSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondAtSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var saves = 0;
        using var racingApp = await CreateAppAsync(factory, testDatabase, new BeforeSave(async token =>
        {
            if (Interlocked.Increment(ref saves) == 1)
            {
                firstAtSave.SetResult();
                await releaseFirst.Task.WaitAsync(token);
            }
            else
            {
                secondAtSave.TrySetResult();
            }
        }));
        using var firstClient = CreateClient(racingApp);
        using var secondClient = CreateClient(racingApp);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var route = $"{MoviesRoute}/{movieId}/reviews";
        var first = firstClient.PostAsJsonAsync(route,
            new ReviewCreateDto { ReviewerName = "First", Comment = "Review", Rating = 4 }, deadline.Token);

        // Hold the first request before its insert so an unprotected second request can also see nine rows.
        await firstAtSave.Task.WaitAsync(deadline.Token);
        var second = secondClient.PostAsJsonAsync(route,
            new ReviewCreateDto { ReviewerName = "Second", Comment = "Review", Rating = 4 }, deadline.Token);
        try
        {
            await Task.WhenAny(secondAtSave.Task, second, Task.Delay(TimeSpan.FromSeconds(1), deadline.Token));
        }
        finally
        {
            releaseFirst.TrySetResult();
        }

        using var firstResponse = await first;
        using var secondResponse = await second;

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        await using var database = testDatabase.CreateContext();
        Assert.Equal(10, await database.Reviews.CountAsync(review => review.MovieId == movieId));
    }

    private static async Task<int> SeedNineReviewsAsync(
        WebApplicationFactory<Program> app, SqlServerTestDatabase testDatabase)
    {
        var movie = await AddMovieWithRelationsAsync(app);
        await using var database = testDatabase.CreateContext();
        database.Reviews.AddRange(Enumerable.Range(2, 8).Select(number => new Review
        {
            MovieId = movie.Id, ReviewerName = $"Reviewer {number}", Comment = "Review", Rating = 4
        }));
        await database.SaveChangesAsync();
        return movie.Id;
    }

    [Fact]
    public async Task CreateReviewPropagatesRatingConstraintFailureWhenMovieExists()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var movie = new Movie { Title = "Arrival", Year = 2016, Genres = { await FindGenreAsync(database, "Science fiction") }, Duration = 116 };
        database.Movies.Add(movie);
        await database.SaveChangesAsync();
        var repository = new ReviewRepository(database);
        var review = new ReviewCreateDto { ReviewerName = "Alex", Comment = "Invalid rating", Rating = 0 };

        // Act and assert. Calling the repository directly exercises the SQL constraint.
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            repository.CreateAsync(movie.Id, review, maximumReviews: 10, CancellationToken.None));
        Assert.Empty(await database.Reviews.ToListAsync());
    }
}
