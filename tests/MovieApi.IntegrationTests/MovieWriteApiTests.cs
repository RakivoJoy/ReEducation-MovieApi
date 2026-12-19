using System.Linq;
using System.Net.Http;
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
/// Verifies movie writes, validation, and concurrent deletion handling.
/// </summary>
public class MovieWriteApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ContentRatingRoundTripsAndAnOmittedPutValuePreservesIt()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var movie = new { title = "Arrival", year = 2016, genres = new[] { "Drama" }, duration = 116 };

        // Act
        using var create = await client.PostAsJsonAsync(MoviesRoute,
            new { movie.title, movie.year, movie.genres, movie.duration, contentRating = "PG-13" });
        var created = await create.Content.ReadFromJsonAsync<MovieDto>();
        Assert.NotNull(created);
        var path = $"{MoviesRoute}/{created.Id}";
        using var preserve = await client.PutAsJsonAsync(path, movie);
        var list = await client.GetFromJsonAsync<MovieDto[]>(MoviesRoute);
        using var clear = await client.PutAsJsonAsync(path,
            new { movie.title, movie.year, movie.genres, movie.duration, contentRating = (string?)null });
        var detail = await client.GetFromJsonAsync<MovieDetailDto>(path + "/details");

        // Assert
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal("PG-13", created.ContentRating);
        Assert.Equal(HttpStatusCode.NoContent, preserve.StatusCode);
        Assert.Equal("PG-13", Assert.Single(list!).ContentRating);
        Assert.Equal(HttpStatusCode.NoContent, clear.StatusCode);
        Assert.NotNull(detail);
        Assert.Null(detail.ContentRating);
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("")]
    public async Task MovieWriteRejectsInvalidContentRating(string rating)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var input = new { title = "Arrival", year = 2016, genres = new[] { "Drama" }, duration = 116, contentRating = rating };

        // Act
        using var create = await client.PostAsJsonAsync(MoviesRoute, input);
        using var update = await client.PutAsJsonAsync($"{MoviesRoute}/{movie.Id}", input);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task PostMovieReturnsCreatedWithLocationAndPersistsMovie()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var request = new MovieCreateDto { Title = "Arrival", Year = 2016, Genres = ["Science fiction"], Duration = 116 };

        // Act
        using var response = await client.PostAsJsonAsync(MoviesRoute, request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var location = response.Headers.Location;
        Assert.NotNull(location);
        var saved = await client.GetFromJsonAsync<MovieDetailDto>(location);
        Assert.NotNull(saved);
        Assert.True(saved.Id > 0);
        Assert.Equal(request.Title, saved.Title);
        Assert.Null(saved.Details);
        Assert.Empty(saved.Reviews);
        Assert.Empty(saved.Actors);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    public async Task WriteMovieRejectsInvalidFields(string method)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var uri = method == "POST" ? MoviesRoute : $"{MoviesRoute}/{movie.Id}";
        using var request = new HttpRequestMessage(new HttpMethod(method), uri)
        {
            Content = JsonContent.Create(new { Title = "", Genres = System.Array.Empty<string>(), Year = 1700, Duration = 0 })
        };

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty("Title", out _));
        Assert.True(errors.TryGetProperty("Genres", out _));
        Assert.True(errors.TryGetProperty("Year", out _));
        Assert.True(errors.TryGetProperty("Duration", out _));
    }

    [Fact]
    public async Task AuthorizedPutUpdatesFieldsAndPreservesRelations()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var uri = $"{MoviesRoute}/{movie.Id}";
        var request = new MovieUpdateDto { Title = "Updated title", Year = 2017, Genres = ["Drama"], Duration = 120 };

        // Act
        using var response = await client.PutAsJsonAsync(uri, request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var changed = await client.GetFromJsonAsync<MovieDetailDto>(uri);
        Assert.NotNull(changed);
        Assert.Equal(request.Title, changed.Title);
        Assert.Equal(request.Year, changed.Year);
        Assert.Equal(request.Genres, changed.Genres);
        Assert.Equal(request.Duration, changed.Duration);
        Assert.NotNull(changed.Details);
        Assert.Equal(movie.Details!.Id, changed.Details.Id);
        Assert.Equal(Assert.Single(movie.Reviews).Id, Assert.Single(changed.Reviews).Id);
        Assert.Equal(Assert.Single(movie.Actors).Id, Assert.Single(changed.Actors).Id);
    }

    [Fact]
    public async Task DeleteMovieRemovesExistingMovie()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var uri = $"{MoviesRoute}/{movie.Id}";

        // Act
        using var response = await client.DeleteAsync(uri);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var missing = await client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MovieWriteReturnsNotFoundWhenMovieIsDeletedBeforeSave(bool update)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var movie = new Movie { Title = "Arrival", Year = 2016, Genres = { await FindGenreAsync(database, "Science fiction") }, Duration = 116 };
        // Remove the movie after it has been loaded so the staged update or delete affects zero rows.
        var deleteMovie = new BeforeSave(async cancellationToken =>
        {
            await database.Movies.Where(candidate => candidate.Id == movie.Id).ExecuteDeleteAsync(cancellationToken);
        });
        using var app = await CreateAppAsync(factory, testDatabase, deleteMovie);
        database.Movies.Add(movie);
        await database.SaveChangesAsync();
        using var client = await CreateAdminApiClientAsync(app);
        var movieRoute = $"{MoviesRoute}/{movie.Id}";

        // Act
        using var response = update
            ? await client.PutAsJsonAsync(movieRoute, new MovieUpdateDto
            {
                Title = "Updated title", Year = movie.Year, Genres = ["Drama"], Duration = movie.Duration
            })
            : await client.DeleteAsync(movieRoute);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(await database.Movies.AnyAsync(candidate => candidate.Id == movie.Id));
    }
}
