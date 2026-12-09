using System.Linq;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.DTOs;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies movie list, filter, and detail routes.
/// </summary>
public class MovieReadApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetMoviesReturnsEmptyListForEmptyCatalog()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);

        // Act
        var movies = await client.GetFromJsonAsync<MovieDto[]>(MoviesRoute);

        // Assert
        Assert.NotNull(movies);
        Assert.Empty(movies);
    }

    [Fact]
    public async Task GetMoviesReturnsSummariesWithoutRelatedData()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var catalog = await client.GetFromJsonAsync<JsonElement>(MoviesRoute);

        // Assert
        var summary = Assert.Single(catalog.EnumerateArray());
        Assert.Equal(movie.Id, summary.GetProperty("id").GetInt32());
        Assert.Equal(movie.Title, summary.GetProperty("title").GetString());
        Assert.False(summary.TryGetProperty("details", out _));
        Assert.False(summary.TryGetProperty("reviews", out _));
        Assert.False(summary.TryGetProperty("actors", out _));
    }

    [Fact]
    public async Task GetMovieReturnsDetailsReviewsAndActors()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var detail = await client.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");

        // Assert
        Assert.NotNull(detail);
        Assert.Equal(movie.Title, detail.Title);
        Assert.NotNull(detail.Details);
        Assert.Equal("English", detail.Details.Language);
        Assert.Equal(5, Assert.Single(detail.Reviews).Rating);
        Assert.Equal("Amy Adams", Assert.Single(detail.Actors).Name);
    }

    [Theory]
    [InlineData("genre=Science+fiction&year=2016&actor=Amy+Adams", true)]
    [InlineData("genre=Science+fiction&year=2016&actor=Tom+Hanks", false)]
    [InlineData("genre=Drama&year=2016&actor=Amy+Adams", false)]
    [InlineData("genre=Science+fiction&year=2022&actor=Amy+Adams", false)]
    public async Task GetMoviesCombinesFilters(string query, bool expectedMatch)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var movies = await client.GetFromJsonAsync<MovieDto[]>($"{MoviesRoute}?{query}");

        // Assert
        Assert.NotNull(movies);
        Assert.Equal(expectedMatch ? new[] { movie.Id } : [], movies.Select(item => item.Id));
    }

    [Fact]
    public async Task GetMovieDetailsReturnsMovieWithDetailsActorsAndReviews()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var details = await client.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}/details");
        using var missing = await client.GetAsync($"{MoviesRoute}/{movie.Id + 1}/details");

        // Assert
        Assert.NotNull(details);
        Assert.Equal(movie.Id, details.Id);
        Assert.Equal(movie.Title, details.Title);
        Assert.Equal(movie.Details!.Synopsis, details.Details?.Synopsis);
        Assert.Equal(Assert.Single(movie.Actors).Name, Assert.Single(details.Actors).Name);
        Assert.Equal(Assert.Single(movie.Reviews).Rating, Assert.Single(details.Reviews).Rating);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task MovieDetailRoutesPreserveMissingDetailsAndOrderRelatedItems()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        await using var database = testDatabase.CreateContext();
        var movie = new Movie { Title = "Arrival", Year = 2016, Genres = { await FindGenreAsync(database, "Science fiction") }, Duration = 116 };
        var firstActor = new Actor { Name = "Jeremy Renner", BirthYear = 1971 };
        var secondActor = new Actor { Name = "Amy Adams", BirthYear = 1974 };
        database.AddRange(movie, firstActor, secondActor);
        await database.SaveChangesAsync();
        movie.Actors.Add(secondActor);
        movie.Actors.Add(firstActor);
        movie.Reviews.Add(new Review { ReviewerName = "Zoe", Comment = "First review", Rating = 5 });
        movie.Reviews.Add(new Review { ReviewerName = "Alex", Comment = "Second review", Rating = 4 });
        await database.SaveChangesAsync();
        var expectedReviewIds = movie.Reviews.Select(review => review.Id).Order().ToArray();
        var expectedActorIds = new[] { firstActor.Id, secondActor.Id }.Order().ToArray();

        // Act
        var detail = await client.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        var detailsRoute = await client.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}/details");

        // Assert
        Assert.NotNull(detail);
        Assert.NotNull(detailsRoute);
        Assert.Null(detail.Details);
        Assert.Null(detailsRoute.Details);
        Assert.Equal(expectedReviewIds, detail.Reviews.Select(review => review.Id));
        Assert.Equal(expectedReviewIds, detailsRoute.Reviews.Select(review => review.Id));
        Assert.Equal(expectedActorIds, detail.Actors.Select(actor => actor.Id));
        Assert.Equal(expectedActorIds, detailsRoute.Actors.Select(actor => actor.Id));
    }
}
