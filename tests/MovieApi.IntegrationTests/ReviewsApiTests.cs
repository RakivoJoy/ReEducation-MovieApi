using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http.Json;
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
            repository.CreateAsync(movie.Id, review, CancellationToken.None));
        Assert.Empty(await database.Reviews.ToListAsync());
    }
}
