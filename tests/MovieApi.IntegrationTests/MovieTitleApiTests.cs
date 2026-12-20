using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies case-insensitive title conflicts on every movie write path.
/// </summary>
public class MovieTitleApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("POST", false)]
    [InlineData("PUT", false)]
    [InlineData("PATCH", false)]
    [InlineData("POST", true)]
    [InlineData("PUT", true)]
    [InlineData("PATCH", true)]
    public async Task DuplicateTitleReturnsConflictIncludingWhenAnotherWriteWinsTheRace(string method, bool concurrent)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        const string winningTitle = "Shared film";
        async Task InsertWinnerAsync(CancellationToken token)
        {
            await using var database = testDatabase.CreateContext();
            var genre = await FindGenreAsync(database);
            database.Movies.Add(new Movie { Title = winningTitle, Year = 2025, Duration = 97, Genres = { genre } });
            await database.SaveChangesAsync(token);
        }

        if (!concurrent)
        {
            await InsertWinnerAsync(CancellationToken.None);
        }

        // Make the title collide at the save boundary even if the request checked it earlier.
        using var racingApp = concurrent ? await CreateAppAsync(factory, testDatabase, new BeforeSave(InsertWinnerAsync)) : null;
        using var editor = await CreateAdminApiClientAsync(racingApp ?? app);
        var route = $"{MoviesRoute}/{movie.Id}";
        var request = new { Title = "SHARED FILM ", Year = 2024, Duration = 110, Genres = new[] { "Drama" } };
        using var patch = new StringContent("""
            [
              { "op": "replace", "path": "/title", "value": "SHARED FILM " },
              { "op": "replace", "path": "/details/synopsis", "value": "This must not persist." }
            ]
            """, Encoding.UTF8, "application/json-patch+json");

        // Act
        using var response = method switch
        {
            "POST" => await editor.PostAsJsonAsync(MoviesRoute, request),
            "PUT" => await editor.PutAsJsonAsync(route, request),
            _ => await editor.PatchAsync(route, patch)
        };

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("A movie with this title already exists.", problem.GetProperty("detail").GetString());
        await using var saved = testDatabase.CreateContext();
        Assert.Equal(1, await saved.Movies.CountAsync(item => item.Title == winningTitle));
        var original = await saved.Movies.Include(item => item.Details).SingleAsync(item => item.Id == movie.Id);
        Assert.Equal(movie.Title, original.Title);
        Assert.Equal(movie.Duration, original.Duration);
        Assert.Equal(movie.Details?.Synopsis, original.Details?.Synopsis);
    }
}
