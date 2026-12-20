using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using MovieApi.DTOs;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.MoviePatchTestClient;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies PATCH validation and the persisted state after accepted and rejected changes.
/// </summary>
public class MoviePatchValidationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] ScienceFiction = ["Science fiction"];
    private static readonly string[] DocumentaryAndScienceFiction = ["Documentary", "Science fiction"];

    [Fact]
    public async Task InvalidFinalStateLeavesMovieAndDetailsUnchanged()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        using var response = await SendPatchAsync(editor, movie.Id, """
            [
              { "op": "replace", "path": "/duration", "value": 105 },
              { "op": "replace", "path": "/details/synopsis", "value": "A different synopsis." },
              { "op": "replace", "path": "/genres", "value": ["Unknown genre"] }
            ]
            """);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.NotNull(saved);
        Assert.Equal(movie.Duration, saved.Duration);
        Assert.Equal(movie.Details?.Synopsis, saved.Details?.Synopsis);
        Assert.Equal(ScienceFiction, saved.Genres);
    }

    [Theory]
    [InlineData(-1, HttpStatusCode.BadRequest)]
    [InlineData(0, HttpStatusCode.NoContent)]
    [InlineData(1, HttpStatusCode.NoContent)]
    public async Task PatchValidatesBudgetBeforeSavingChanges(int budget, HttpStatusCode expected)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        using var response = await SendPatchAsync(editor, movie.Id, $$"""
            [
              { "op": "replace", "path": "/duration", "value": 105 },
              { "op": "replace", "path": "/details/budget", "value": {{budget}} }
            ]
            """);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        var saved = await editor.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.NotNull(saved);
        Assert.Equal(expected == HttpStatusCode.NoContent ? 105 : movie.Duration, saved.Duration);
        Assert.Equal(expected == HttpStatusCode.NoContent ? budget : movie.Details?.Budget, saved.Details?.Budget);
    }

    [Theory]
    [InlineData(1_000_000, HttpStatusCode.NoContent)]
    [InlineData(1_000_001, HttpStatusCode.BadRequest)]
    public async Task PatchValidatesTheFinalGenreAndBudgetTogether(int budget, HttpStatusCode expected)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        // Adding Documentary comes first, while the stored budget still exceeds its limit.
        using var response = await SendPatchAsync(editor, movie.Id, $$"""
            [
              { "op": "replace", "path": "/genres", "value": ["Science fiction", "Documentary"] },
              { "op": "replace", "path": "/details/budget", "value": {{budget}} }
            ]
            """);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.NotNull(saved);
        if (expected == HttpStatusCode.NoContent)
        {
            Assert.Equal(DocumentaryAndScienceFiction, saved.Genres);
            Assert.Equal(budget, saved.Details?.Budget);
        }
        else
        {
            Assert.Equal(ScienceFiction, saved.Genres);
            Assert.Equal(movie.Details?.Budget, saved.Details?.Budget);
        }
    }

    [Fact]
    public async Task GenreOnlyEditUsesTheStoredBudget()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var route = $"{MoviesRoute}/{movie.Id}";
        var request = new MovieUpdateDto
        {
            Title = movie.Title, Year = movie.Year, Duration = movie.Duration, Genres = ["Science fiction", "Documentary"]
        };

        // Act
        using var put = await editor.PutAsJsonAsync(route, request);
        using var patch = await SendPatchAsync(editor, movie.Id, """
            [{ "op": "replace", "path": "/genres", "value": ["Science fiction", "Documentary"] }]
            """);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, patch.StatusCode);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>(route);
        Assert.NotNull(saved);
        Assert.Equal(ScienceFiction, saved.Genres);
        Assert.Equal(movie.Details?.Budget, saved.Details?.Budget);
    }

    [Fact]
    public async Task BudgetOnlyPatchUsesTheStoredGenreAssignments()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = await CreateAdminApiClientAsync(app);
        await using var database = testDatabase.CreateContext();
        var movie = new Movie
        {
            Title = "Documentary budget", Year = 2025, Duration = 97, Genres = { await FindGenreAsync(database, "Documentary") },
            Details = new MovieDetails { Synopsis = "A documentary.", Language = "English", Budget = 1_000_000m }
        };
        database.Movies.Add(movie);
        await database.SaveChangesAsync();

        // Act
        using var response = await SendPatchAsync(editor, movie.Id, """
            [{ "op": "replace", "path": "/details/budget", "value": 1000001 }]
            """);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.Equal(1_000_000m, saved?.Details?.Budget);
    }

    [Theory]
    [InlineData("""[{"op": """)]
    [InlineData("""[null]""")]
    [InlineData("""[{"op":"replace","path":"/details/id","value":42}]""")]
    [InlineData("""[{"op":"remove","path":"/details/synopsis"}]""")]
    [InlineData("""[{"op":"replace","path":"/contentRating"}]""")]
    [InlineData("""[{"op":"replace","path":"/duration","value":105},{"op":"replace","path":"/details/language","value":""}]""")]
    [InlineData("""[{"op":"replace","path":"/details/synopsis","value":"First change."},{"op":"replace","path":"/year","value":1.5}]""")]
    [InlineData("""[{"op":"replace","path":"/duration","value":105}]""", "application/json", HttpStatusCode.UnsupportedMediaType)]
    public async Task InvalidPatchReturnsProblemDetailsAndPreservesBothRecords(
        string body, string mediaType = "application/json-patch+json", HttpStatusCode expected = HttpStatusCode.BadRequest)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        using var response = await SendPatchAsync(editor, movie.Id, body, mediaType);

        // Assert
        await AssertProblemAsync(response, expected);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.NotNull(saved);
        Assert.Equal(movie.Duration, saved.Duration);
        Assert.Equal(movie.Year, saved.Year);
        Assert.Equal(movie.Details?.Synopsis, saved.Details?.Synopsis);
        Assert.Equal(movie.Details?.Language, saved.Details?.Language);
    }
}
