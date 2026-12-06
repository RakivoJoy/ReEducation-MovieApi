using System;
using System.Linq;
using System.Net;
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

/// <summary>Exercises the movie list's SQL paging and HTTP metadata with a populated catalog.</summary>
public class MoviePaginationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("", 1, 10, 11, 10)]
    [InlineData("?page=2&pageSize=10", 2, 10, 11, 10)]
    [InlineData("?pageSize=110", 1, 100, 2, 100)]
    [InlineData("?page=2&pageSize=110", 2, 100, 2, 1)]
    [InlineData("?page=2147483647&pageSize=100", int.MaxValue, 100, 2, 0)]
    public async Task ListPagesMoviesAndReportsTheEffectiveSize(
        string query, int page, int pageSize, int totalPages, int itemCount)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        using var client = MovieApiTestHost.CreateClient(app);
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
        var drama = await MovieApiTestHost.FindGenreAsync(database);
        // One row spills onto page two at the size cap. Reversed titles make insertion order distinguishable from sort order.
        var movies = Enumerable.Range(1, 101).Select(number => new Movie
        {
            Title = $"Paging movie {102 - number:D3}", Year = 2024, Genres = { drama }, Duration = 100
        }).ToArray();
        database.Movies.AddRange(movies);
        await database.SaveChangesAsync();

        using var response = await client.GetAsync(MovieApiTestHost.MoviesRoute + query);

        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<MovieDto[]>();
        Assert.NotNull(items);
        // The largest page number must return no items even when its offset exceeds Int32.MaxValue.
        var expectedIds = page == int.MaxValue
            ? []
            : movies.OrderBy(movie => movie.Title, StringComparer.Ordinal)
                .Skip((page - 1) * pageSize).Take(itemCount).Select(movie => movie.Id);
        Assert.Equal(expectedIds, items.Select(movie => movie.Id));
        using var metadata = JsonDocument.Parse(Assert.Single(response.Headers.GetValues("X-Pagination")));
        Assert.Equal(101, metadata.RootElement.GetProperty("totalItems").GetInt32());
        Assert.Equal(page, metadata.RootElement.GetProperty("currentPage").GetInt32());
        Assert.Equal(totalPages, metadata.RootElement.GetProperty("totalPages").GetInt32());
        Assert.Equal(pageSize, metadata.RootElement.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task FiltersAreAppliedBeforeCountAndPage()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        using var client = MovieApiTestHost.CreateClient(app);
        await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
        database.Movies.Add(new Movie { Title = "Earlier title", Genres = { await MovieApiTestHost.FindGenreAsync(database) }, Year = 2016, Duration = 100 });
        await database.SaveChangesAsync();

        using var response = await client.GetAsync("/api/movies?genre=Science+fiction&year=2016&actor=Amy+Adams&pageSize=1");

        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<MovieDto[]>();
        Assert.NotNull(items);
        Assert.Equal("Arrival", Assert.Single(items).Title);
        using var metadata = JsonDocument.Parse(Assert.Single(response.Headers.GetValues("X-Pagination")));
        Assert.Equal(1, metadata.RootElement.GetProperty("totalItems").GetInt32());
    }

    [Fact]
    public async Task EmptyCatalogReportsZeroPages()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        using var client = MovieApiTestHost.CreateClient(app);

        using var response = await client.GetAsync(MovieApiTestHost.MoviesRoute);

        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<MovieDto[]>();
        Assert.NotNull(items);
        Assert.Empty(items);
        using var metadata = JsonDocument.Parse(Assert.Single(response.Headers.GetValues("X-Pagination")));
        Assert.Equal(0, metadata.RootElement.GetProperty("totalPages").GetInt32());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=-1")]
    [InlineData("page=abc")]
    public async Task InvalidPagingReturnsValidationProblemDetails(string query)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        using var client = MovieApiTestHost.CreateClient(app);

        using var response = await client.GetAsync(MovieApiTestHost.MoviesRoute + "?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
