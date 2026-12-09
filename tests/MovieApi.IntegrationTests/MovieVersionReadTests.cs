using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies movie list routing and response compatibility over HTTP.</summary>
public class MovieVersionReadTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task MovieListVersionsReturnTheSameFilteredPageInTheirOwnFormats()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        await using var database = testDatabase.CreateContext();
        var drama = await FindGenreAsync(database);
        database.Movies.AddRange(
            new Movie { Title = "Alpha", Year = 2024, Genres = { drama }, Duration = 100 },
            new Movie { Title = "Bravo", Year = 2024, Genres = { drama }, Duration = 100 },
            new Movie { Title = "Aardvark", Year = 2023, Genres = { drama }, Duration = 100 });
        await database.SaveChangesAsync();
        const string query = "?year=2024&page=2&pageSize=1";

        // Act
        using var legacy = await client.GetAsync("/api/movies" + query);
        using var v1 = await client.GetAsync("/api/v1/movies" + query);
        using var v2 = await client.GetAsync("/api/v2/movies" + query);

        // Assert
        legacy.EnsureSuccessStatusCode();
        v1.EnsureSuccessStatusCode();
        v2.EnsureSuccessStatusCode();
        var legacyItems = await legacy.Content.ReadFromJsonAsync<JsonElement>();
        var v1Items = await v1.Content.ReadFromJsonAsync<JsonElement>();
        var v2Body = await v2.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bravo", Assert.Single(legacyItems.EnumerateArray()).GetProperty("title").GetString());
        Assert.True(JsonElement.DeepEquals(legacyItems, v1Items));
        Assert.True(JsonElement.DeepEquals(legacyItems, v2Body.GetProperty("items")));

        using var legacyPagination = JsonDocument.Parse(Assert.Single(legacy.Headers.GetValues("X-Pagination")));
        using var v1Pagination = JsonDocument.Parse(Assert.Single(v1.Headers.GetValues("X-Pagination")));
        using var expectedPagination = JsonDocument.Parse("""{"totalItems":2,"currentPage":2,"totalPages":2,"pageSize":1}""");
        Assert.True(JsonElement.DeepEquals(expectedPagination.RootElement, legacyPagination.RootElement));
        Assert.True(JsonElement.DeepEquals(expectedPagination.RootElement, v1Pagination.RootElement));
        Assert.True(JsonElement.DeepEquals(expectedPagination.RootElement, v2Body.GetProperty("pagination")));
        Assert.False(v2.Headers.Contains("X-Pagination"));
    }

    [Theory]
    [InlineData("/api/movies?page=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/v1/movies?page=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/v2/movies?page=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/v99/movies", HttpStatusCode.NotFound)]
    public async Task InvalidPagingAndUnsupportedVersionsReturnExpectedStatus(string path, HttpStatusCode expected)
    {
        using var client = CreateClient(factory);

        using var response = await client.GetAsync(path);

        Assert.Equal(expected, response.StatusCode);
    }
}
