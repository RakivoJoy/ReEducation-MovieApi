using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using MovieApi.DTOs;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies partial movie updates, their HTTP contract, and the persisted aggregate.
/// </summary>
public class MoviePatchApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] ScienceFiction = ["Science fiction"];
    private static readonly string[] DocumentaryAndScienceFiction = ["Documentary", "Science fiction"];

    [Fact]
    public async Task PatchUpdatesMovieAndDetailsTogether()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = CreateEditorApiClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        using var response = await SendPatchAsync(editor, movie.Id, """
            [
              { "op": "replace", "path": "/duration", "value": 105 },
              { "op": "replace", "path": "/details/synopsis", "value": "A verified synopsis." }
            ]
            """);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.NotNull(saved);
        Assert.Equal(105, saved.Duration);
        Assert.Equal("A verified synopsis.", saved.Details?.Synopsis);
        Assert.Equal(movie.Details?.Language, saved.Details?.Language);
        Assert.Equal(movie.Details?.Id, saved.Details?.Id);
        Assert.Equal(movie.Title, saved.Title);
    }

    [Fact]
    public async Task PatchCanExplicitlyClearTheOptionalContentRating()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = CreateEditorApiClient(app);
        var movie = await AddMovieWithRelationsAsync(app);
        using var set = await SendPatchAsync(editor, movie.Id, """
            [{ "op": "replace", "path": "/contentRating", "value": "PG" }]
            """);
        set.EnsureSuccessStatusCode();
        var route = $"{MoviesRoute}/{movie.Id}";
        var rated = await editor.GetFromJsonAsync<MovieDetailDto>(route);

        // Act
        using var cleared = await SendPatchAsync(editor, movie.Id, """
            [{ "op": "replace", "path": "/contentRating", "value": null }]
            """);

        // Assert
        Assert.Equal("PG", rated?.ContentRating);
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>(route);
        Assert.NotNull(saved);
        Assert.Null(saved.ContentRating);
    }

    [Theory]
    [InlineData(null, null, false, HttpStatusCode.Unauthorized)]
    [InlineData("Catalog.Write", "Catalog.Viewer", false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Read", "Catalog.Editor", false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Write", "Catalog.Editor", true, HttpStatusCode.Unauthorized)]
    public async Task PatchRequiresTheBearerAudienceWriteScopeAndEditorRole(
        string? scope, string? role, bool wrongAudience, HttpStatusCode expected)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);
        if (scope is not null)
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", CatalogTestTokens.Create(scope, role, wrongAudience));
        }

        // Act
        using var response = await SendPatchAsync(client, movie.Id, """
            [
              { "op": "replace", "path": "/duration", "value": 105 },
              { "op": "replace", "path": "/details/synopsis", "value": "Unauthorized edit." }
            ]
            """);

        // Assert
        await AssertProblemAsync(response, expected);
        var saved = await client.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.NotNull(saved);
        Assert.Equal(movie.Duration, saved.Duration);
        Assert.Equal(movie.Details?.Synopsis, saved.Details?.Synopsis);
    }

    [Fact]
    public async Task PatchCanCreateDetailsForAMovieWithoutThem()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = CreateEditorApiClient(app);
        await using var database = testDatabase.CreateContext();
        var movie = new Movie { Title = "No details", Year = 2025, Duration = 97, Genres = { await FindGenreAsync(database) } };
        database.Movies.Add(movie);
        await database.SaveChangesAsync();

        // Act
        using var response = await SendPatchAsync(editor, movie.Id, """
            [
              { "op": "replace", "path": "/duration", "value": 105 },
              { "op": "replace", "path": "/details", "value": { "synopsis": "New details.", "language": "English" } }
            ]
            """);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await editor.GetFromJsonAsync<MovieDetailDto>($"{MoviesRoute}/{movie.Id}");
        Assert.Equal(105, saved?.Duration);
        Assert.Equal("New details.", saved?.Details?.Synopsis);
        Assert.Equal(0m, saved?.Details?.Budget);
    }

    [Fact]
    public async Task InvalidFinalStateLeavesMovieAndDetailsUnchanged()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = CreateEditorApiClient(app);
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

    [Fact]
    public async Task PatchReturnsNotFoundForMissingMovie()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var editor = CreateEditorApiClient(app);

        // Act
        using var response = await SendPatchAsync(editor, int.MaxValue, """
            [{ "op": "replace", "path": "/title", "value": "Missing movie" }]
            """);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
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
        using var editor = CreateEditorApiClient(app);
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
        using var editor = CreateEditorApiClient(app);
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
        using var editor = CreateEditorApiClient(app);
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
        using var editor = CreateEditorApiClient(app);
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
        using var editor = CreateEditorApiClient(app);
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LosingPatchCannotOverwriteAConcurrentEdit(bool winnerUsesPatch)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        using var winner = CreateEditorApiClient(app);
        var route = $"{MoviesRoute}/{movie.Id}";
        // Stage both changes before the winner saves. The details-only winner must advance
        // the movie version too, so both losing changes roll back together.
        using var racingApp = await CreateAppAsync(factory, testDatabase, new BeforeSave(async token =>
        {
            using var response = winnerUsesPatch
                ? await SendPatchAsync(winner, movie.Id, """
                    [{ "op": "replace", "path": "/details/synopsis", "value": "Winning synopsis." }]
                    """, cancellationToken: token)
                : await winner.PutAsJsonAsync(route, new MovieUpdateDto
                {
                    Title = "Winning title", Year = movie.Year, Duration = movie.Duration, Genres = ["Science fiction"]
                }, token);
            response.EnsureSuccessStatusCode();
        }));
        using var loser = CreateEditorApiClient(racingApp);

        // Act
        using var conflict = await SendPatchAsync(loser, movie.Id, """
            [
              { "op": "replace", "path": "/title", "value": "Losing title" },
              { "op": "replace", "path": "/details/language", "value": "Losing language" }
            ]
            """);

        // Assert
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict);
        var saved = await winner.GetFromJsonAsync<MovieDetailDto>(route);
        Assert.NotNull(saved);
        Assert.Equal(winnerUsesPatch ? movie.Title : "Winning title", saved.Title);
        Assert.Equal(winnerUsesPatch ? "Winning synopsis." : movie.Details?.Synopsis, saved.Details?.Synopsis);
        Assert.Equal(movie.Details?.Language, saved.Details?.Language);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
    }

    private static async Task<HttpResponseMessage> SendPatchAsync(
        HttpClient client, int movieId, string body, string mediaType = "application/json-patch+json",
        CancellationToken cancellationToken = default)
    {
        using var content = new StringContent(body, Encoding.UTF8, mediaType);
        return await client.PatchAsync($"{MoviesRoute}/{movieId}", content, cancellationToken);
    }
}
