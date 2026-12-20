using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies the shared paging contract on actor, review, and forecast lists.</summary>
public class ListPaginationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ActorPagesFollowIdentifierOrder()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        using var client = MovieApiTestHost.CreateClient(app);
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
        var actors = Enumerable.Range(1, 11)
            .Select(index => new Actor { Name = $"Actor {index}", BirthYear = 1980 }).ToArray();
        database.Actors.AddRange(actors);
        await database.SaveChangesAsync();

        using var response = await client.GetAsync("/api/actors?page=2");

        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<ActorDto[]>();
        Assert.NotNull(items);
        Assert.Equal(actors.Max(actor => actor.Id), Assert.Single(items).Id);
        AssertMetadata(response, total: 11, page: 2, totalPages: 2, size: 10);
    }

    [Fact]
    public async Task ReviewCountIsScopedToTheMovieBeforePaging()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        using var client = MovieApiTestHost.CreateClient(app);
        var movie = await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        await MovieApiTestHost.AddMovieWithRelationsAsync(app, title: "Another reviewed film");
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
        var review = new Review { MovieId = movie.Id, ReviewerName = "Second", Comment = "For this movie", Rating = 4 };
        database.Reviews.Add(review);
        await database.SaveChangesAsync();

        using var response = await client.GetAsync($"/api/movies/{movie.Id}/reviews?pageSize=1&page=2");

        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<ReviewDto[]>();
        Assert.NotNull(items);
        Assert.Equal(review.Id, Assert.Single(items).Id);
        AssertMetadata(response, total: 2, page: 2, totalPages: 2, size: 1);
    }

    [Fact]
    public async Task ExistingMovieWithNoReviewsGetsAnEmptyPageWhileAMissingMovieGets404()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        using var client = MovieApiTestHost.CreateClient(app);
        var movie = await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        var review = Assert.Single(movie.Reviews);
        using var editor = await MovieApiTestHost.CreateAdminApiClientAsync(app);
        using var deleteResponse = await editor.DeleteAsync($"/api/reviews/{review.Id}");
        deleteResponse.EnsureSuccessStatusCode();

        using var emptyResponse = await client.GetAsync($"/api/movies/{movie.Id}/reviews");
        using var missingResponse = await client.GetAsync("/api/movies/2147483647/reviews");

        emptyResponse.EnsureSuccessStatusCode();
        var items = await emptyResponse.Content.ReadFromJsonAsync<ReviewDto[]>();
        Assert.NotNull(items);
        Assert.Empty(items);
        AssertMetadata(emptyResponse, total: 0, page: 1, totalPages: 0, size: 10);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
        Assert.False(missingResponse.Headers.Contains("X-Pagination"));
    }

    [Theory]
    [InlineData("", 1, 10, 1, 5)]
    [InlineData("?page=3&pageSize=2", 3, 2, 3, 1)]
    [InlineData("?page=4&pageSize=2", 4, 2, 3, 0)]
    public async Task ForecastPagesKeepTheFiveDayHorizon(
        string query, int page, int pageSize, int totalPages, int itemCount)
    {
        using var client = MovieApiTestHost.CreateClient(factory);

        using var response = await client.GetAsync("/weatherforecast" + query);

        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<WeatherForecast[]>();
        Assert.NotNull(items);
        Assert.Equal(itemCount, items.Length);
        AssertMetadata(response, total: 5, page, totalPages, pageSize);
    }

    private static void AssertMetadata(HttpResponseMessage response, int total, int page, int totalPages, int size)
    {
        using var metadata = JsonDocument.Parse(Assert.Single(response.Headers.GetValues("X-Pagination")));
        Assert.Equal(total, metadata.RootElement.GetProperty("totalItems").GetInt32());
        Assert.Equal(page, metadata.RootElement.GetProperty("currentPage").GetInt32());
        Assert.Equal(totalPages, metadata.RootElement.GetProperty("totalPages").GetInt32());
        Assert.Equal(size, metadata.RootElement.GetProperty("pageSize").GetInt32());
    }
}
