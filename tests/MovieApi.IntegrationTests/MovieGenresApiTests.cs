using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.DTOs;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies multi-genre catalog writes, reads, and filtered totals through HTTP.</summary>
public class MovieGenresApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] DocumentaryAndDrama = ["Documentary", "Drama"];
    private static readonly string[] ScienceFiction = ["Science fiction"];
    private static readonly string[] FantasyAndScienceFiction = ["Fantasy", "Science fiction"];

    [Fact]
    public async Task CreateResolvesAliasesAndReturnsEachCanonicalGenreOnce()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);

        using var response = await client.PostAsJsonAsync(MoviesRoute, CreateInput(["Drama", " documentary ", "DRAMA"]));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<MovieDto>();
        Assert.NotNull(summary);
        Assert.Equal(DocumentaryAndDrama, summary.Genres);
        var detail = await client.GetFromJsonAsync<MovieDetailDto>(response.Headers.Location);
        Assert.Equal(summary.Genres, detail?.Genres);
        await using var database = testDatabase.CreateContext();
        Assert.Equal(2, await database.MovieGenres.CountAsync());
        Assert.Equal(5, await database.Genres.CountAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Mystery that does not exist")]
    public async Task RejectedCreateLeavesAllCatalogTablesUnchanged(string? invalidGenre)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var genres = invalidGenre is null ? [] : new[] { "Drama", invalidGenre };

        using var response = await client.PostAsJsonAsync(MoviesRoute, CreateInput(genres));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(error.GetProperty("errors").TryGetProperty("Genres", out _));
        await using var database = testDatabase.CreateContext();
        Assert.False(await database.Movies.AnyAsync());
        Assert.False(await database.MovieGenres.AnyAsync());
        Assert.Equal(5, await database.Genres.CountAsync());
    }

    [Fact]
    public async Task InvalidReplacementPreservesFieldsAndLinksAndValidReplacementUpdatesBoth()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        var movie = await AddMovieWithRelationsAsync(app, budget: 1_000_000m);
        var route = $"{MoviesRoute}/{movie.Id}";

        using var rejected = await client.PutAsJsonAsync(route, UpdateInput(["Drama", "Unknown"]));
        var original = await client.GetFromJsonAsync<MovieDetailDto>(route);
        using var accepted = await client.PutAsJsonAsync(route, UpdateInput(["Documentary", "Drama"]));
        var updated = await client.GetFromJsonAsync<MovieDetailDto>(route);

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(movie.Title, original?.Title);
        Assert.Equal(ScienceFiction, original?.Genres);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal("Replacement", updated?.Title);
        Assert.Equal(DocumentaryAndDrama, updated?.Genres);
    }

    [Fact]
    public async Task FilteringByEitherGenreCountsTheMovieOnceAndPagesTheFilteredSet()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = await CreateAdminApiClientAsync(app);
        using var created = await client.PostAsJsonAsync(MoviesRoute, CreateInput(["Documentary", "Drama"]));
        created.EnsureSuccessStatusCode();
        var movie = await created.Content.ReadFromJsonAsync<MovieDto>();
        var otherMovie = CreateInput(["Mystery"]);
        otherMovie.Title = "Mystery festival film";
        using var other = await client.PostAsJsonAsync(MoviesRoute, otherMovie);
        other.EnsureSuccessStatusCode();

        foreach (var name in new[] { "documentary", "Drama" })
        {
            using var response = await client.GetAsync($"{MoviesRoute}?genre={name}&pageSize=1");
            response.EnsureSuccessStatusCode();
            var items = await response.Content.ReadFromJsonAsync<MovieDto[]>();
            Assert.NotNull(items);
            Assert.Equal(movie?.Id, Assert.Single(items).Id);
            using var metadata = JsonDocument.Parse(Assert.Single(response.Headers.GetValues("X-Pagination")));
            Assert.Equal(1, metadata.RootElement.GetProperty("totalItems").GetInt32());
        }

        var secondPage = await client.GetFromJsonAsync<MovieDto[]>($"{MoviesRoute}?genre=Drama&pageSize=1&page=2");
        Assert.Empty(secondPage!);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConcurrentGenreReplacementsCannotMergeTheirSelections(bool overlapping)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        using var winner = await CreateAdminApiClientAsync(app);
        var route = $"{MoviesRoute}/{movie.Id}";
        // Both editors see the original genre set. Commit the winner before the losing save can write its links.
        using var losingApp = await CreateAppAsync(factory, testDatabase, new BeforeSave(async cancellationToken =>
        {
            using var response = await winner.PutAsJsonAsync(route, UpdateInput(["Fantasy", "Science fiction"]), cancellationToken);
            response.EnsureSuccessStatusCode();
        }));
        using var loser = await CreateAdminApiClientAsync(losingApp);

        // Exercise both a shared new link and a shared original link to catch mixed genre sets.
        var loserGenres = overlapping ? new[] { "Drama", "Fantasy" } : new[] { "Drama", "Science fiction" };
        using var conflict = await loser.PutAsJsonAsync(route, UpdateInput(loserGenres));

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var saved = await winner.GetFromJsonAsync<MovieDetailDto>(route);
        Assert.Equal(FantasyAndScienceFiction, saved?.Genres);
    }

    private static MovieCreateDto CreateInput(string[] genres) => new()
    {
        Title = "Festival film", Year = 2024, Duration = 105, Genres = genres
    };

    private static MovieUpdateDto UpdateInput(string[] genres) => new()
    {
        Title = "Replacement", Year = 2023, Duration = 115, Genres = genres
    };
}
