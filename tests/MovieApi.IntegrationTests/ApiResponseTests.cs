using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.Models;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies HTTP responses from the sample endpoint and catalog API.</summary>
public class ApiResponseTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task WeatherForecastReturnsFiveForecastsWithoutAuthentication()
    {
        // Arrange: Create an HTTP client without credentials. Using declarations dispose resources at scope exit.
        using var client = CreateClient(factory, allowAutoRedirect: false);

        // Act: Send the request through the real ASP.NET Core routing and middleware pipeline.
        using var response = await client.GetAsync("/WeatherForecast");

        // Assert: Check HTTP 200 before deserializing the response body into the forecast DTO array.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var forecasts = await response.Content.ReadFromJsonAsync<WeatherForecast[]>();
        Assert.NotNull(forecasts);
        Assert.Equal(5, forecasts.Length);
        // Assert each randomly generated forecast has a summary without depending on its exact value.
        Assert.All(forecasts, forecast => Assert.False(string.IsNullOrWhiteSpace(forecast.Summary)));
    }

    [Fact]
    public async Task WeatherForecastRejectsAnUnsupportedResponseFormat()
    {
        using var client = CreateClient(factory, allowAutoRedirect: false);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/xml");

        using var response = await client.GetAsync("/WeatherForecast");

        Assert.Equal(HttpStatusCode.NotAcceptable, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/actors", """{"name":"","birthYear":0}""", "Name", "BirthYear")]
    [InlineData("PUT", "/api/actors/1", """{"name":"","birthYear":0}""", "Name", "BirthYear")]
    [InlineData("POST", "/api/movies/1/reviews", """{"reviewerName":"","rating":6}""", "ReviewerName", "Rating")]
    public async Task InvalidRequestsReturnValidationErrors(
        string method, string path, string json, string requiredField, string rangeField)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty(requiredField, out _));
        Assert.True(errors.TryGetProperty(rangeField, out _));
    }

    [Theory]
    [InlineData("/api/movies/1")]
    [InlineData("/api/movies/1/reviews")]
    [InlineData("/api/actors/1")]
    public async Task GetMissingResourceReturnsNotFound(string path)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);

        // Act
        using var response = await client.GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PostMapsSqlServerConstraintFailuresAfterAConcurrentWrite(bool assigningCast)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var movie = new Movie { Title = "Arrival", Year = 2016, Genres = { await FindGenreAsync(database, "Science fiction") }, Duration = 116 };
        var actor = new Actor { Name = "Amy Adams", BirthYear = 1974 };
        // Race the lookup with a cast insert or movie delete. SQL Server must reject the losing write
        // with a duplicate key or a missing foreign key, respectively.
        var concurrentWrite = new BeforeSave(async cancellationToken =>
        {
            if (assigningCast)
            {
                database.MovieActors.Add(new MovieActor { MovieId = movie.Id, ActorId = actor.Id, Role = "First role" });
                await database.SaveChangesAsync(cancellationToken);
            }
            else
            {
                await database.Movies.Where(item => item.Id == movie.Id).ExecuteDeleteAsync(cancellationToken);
            }
        });
        using var app = await CreateAppAsync(factory, testDatabase, concurrentWrite);
        database.AddRange(movie, actor);
        await database.SaveChangesAsync();
        using var client = await CreateAdminApiClientAsync(app);

        // Act
        using var response = assigningCast
            ? await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id}/actors/{actor.Id}", new { Role = "Second role" })
            : await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id}/reviews", new { ReviewerName = "Alex", Comment = "Review", Rating = 5 });

        // Assert
        Assert.Equal(assigningCast ? HttpStatusCode.Conflict : HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)response.StatusCode, problem.GetProperty("status").GetInt32());
        if (assigningCast)
        {
            Assert.Equal("This actor already has a role for this movie.", problem.GetProperty("detail").GetString());
            var link = Assert.Single(await database.MovieActors.AsNoTracking()
                .Where(item => item.MovieId == movie.Id && item.ActorId == actor.Id)
                .ToListAsync());
            Assert.Equal("First role", link.Role);
        }
    }
}
