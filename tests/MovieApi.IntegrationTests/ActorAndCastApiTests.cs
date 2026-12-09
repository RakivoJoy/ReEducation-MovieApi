using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Data;
using MovieApi.DTOs;
using MovieApi.Models;
using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies actor profile endpoints.</summary>
public class ActorsApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task LegacyAndV1ActorReadsReturnTheSameProfileAndNotFoundStatus()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        var actor = Assert.Single(movie.Actors);
        using var client = CreateClient(app);

        // Act
        var legacy = await client.GetFromJsonAsync<ActorDto>($"/api/actors/{actor.Id}");
        var versioned = await client.GetFromJsonAsync<ActorDto>($"/api/v1/actors/{actor.Id}");
        using var legacyMissing = await client.GetAsync("/api/actors/2147483647");
        using var versionedMissing = await client.GetAsync("/api/v1/actors/2147483647");

        // Assert
        Assert.Equal(new ActorDto(actor.Id, actor.Name, actor.BirthYear), legacy);
        Assert.Equal(legacy, versioned);
        Assert.Equal(HttpStatusCode.NotFound, legacyMissing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, versionedMissing.StatusCode);
    }

    [Fact]
    public async Task ActorCanBeCreatedUpdatedAndListed()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        const string actorsRoute = "/api/actors";

        // Act
        using var created = await client.PostAsJsonAsync(actorsRoute, new { Name = "Tom Hanks", BirthYear = 1956 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = Assert.IsType<Uri>(created.Headers.Location, exactMatch: false);
        var actor = await client.GetFromJsonAsync<ActorDto>(location);
        using var updated = await client.PutAsJsonAsync(location, new { Name = "Thomas Hanks", BirthYear = 1956 });
        var actors = await client.GetFromJsonAsync<ActorDto[]>(actorsRoute);

        // Assert
        Assert.Equal("Tom Hanks", actor?.Name);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal("Thomas Hanks", Assert.Single(actors!).Name);
    }

    [Fact]
    public async Task PutActorReturnsNotFoundWithoutCreatingActor()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        var update = new ActorUpdateDto { Name = "Tom Hanks", BirthYear = 1956 };

        // Act
        using var response = await client.PutAsJsonAsync("/api/actors/1", update);
        var actors = await client.GetFromJsonAsync<ActorDto[]>("/api/actors");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.NotNull(actors);
        Assert.Empty(actors);
    }
}

/// <summary>Verifies movie cast assignment endpoints.</summary>
public class CastApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] ActorJsonProperties = ["birthYear", "id", "name"];

    [Fact]
    public async Task ConcurrentCastAssignmentsCompeteForTheTenthDocumentarySlot()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        await using var database = testDatabase.CreateContext();
        var movie = await AddMovieWithCastAsync(database, "Documentary", 9);
        var candidates = Enumerable.Range(1, 2)
            .Select(number => new Actor { Name = $"Candidate {number}", BirthYear = 1980 }).ToArray();
        database.Actors.AddRange(candidates);
        await database.SaveChangesAsync();
        var firstAtSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var saves = 0;
        using var racingApp = await CreateAppAsync(factory, testDatabase, new BeforeSave(async token =>
        {
            if (Interlocked.Increment(ref saves) == 1)
            {
                firstAtSave.SetResult();
                await releaseFirst.Task.WaitAsync(token);
            }
        }));
        using var client = CreateEditorApiClient(racingApp);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var route = $"{MoviesRoute}/{movie.Id}/actors";

        // Act
        var first = client.PostAsJsonAsync($"{route}/{candidates[0].Id}", new { Role = "Narrator" }, deadline.Token);
        // Keep the tenth slot open at the first save so an unprotected second request can also count nine links.
        await firstAtSave.Task.WaitAsync(deadline.Token);
        var second = client.PostAsJsonAsync($"{route}/{candidates[1].Id}", new { Role = "Interviewer" }, deadline.Token);
        try
        {
            await Task.WhenAny(second, Task.Delay(TimeSpan.FromSeconds(1), deadline.Token));
        }
        finally
        {
            releaseFirst.TrySetResult();
        }

        using var firstResponse = await first;
        using var secondResponse = await second;

        // Assert
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(10, await database.MovieActors.CountAsync(member => member.MovieId == movie.Id));
    }

    [Theory]
    [InlineData(10, HttpStatusCode.NoContent)]
    [InlineData(11, HttpStatusCode.BadRequest)]
    public async Task PuttingDocumentaryGenreValidatesTheExistingCast(int castSize, HttpStatusCode expected)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        await using var database = testDatabase.CreateContext();
        var movie = await AddMovieWithCastAsync(database, "Drama", castSize);
        var request = new MovieUpdateDto
        {
            Title = movie.Title, Year = movie.Year, Duration = movie.Duration, Genres = ["Drama", "Documentary"]
        };

        // Act
        using var response = await client.PutAsJsonAsync($"{MoviesRoute}/{movie.Id}", request);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(expected == HttpStatusCode.NoContent, await database.Movies
            .AnyAsync(item => item.Id == movie.Id && item.Genres.Any(genre => genre.Name == "Documentary")));
    }

    private static async Task<Movie> AddMovieWithCastAsync(MovieDbContext database, string genre, int size)
    {
        var movie = new Movie { Title = "Cast limit", Year = 2021, Duration = 90, Genres = { await FindGenreAsync(database, genre) } };
        foreach (var number in Enumerable.Range(1, size))
        {
            movie.Actors.Add(new Actor { Name = $"Cast member {number}", BirthYear = 1980 });
        }

        database.Movies.Add(movie);
        await database.SaveChangesAsync();
        return movie;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PostMovieActorSavesRoleForNewAndExistingLinks(bool existingLink)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var actor = Assert.Single(movie.Actors);
        if (!existingLink)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
            actor = new Actor { Name = "Jeremy Renner", BirthYear = 1971 };
            database.Actors.Add(actor);
            await database.SaveChangesAsync();
        }
        var movieRoute = $"{MoviesRoute}/{movie.Id}";
        var castRoute = $"{movieRoute}/actors/{actor.Id}";
        var before = await client.GetFromJsonAsync<MovieDetailDto>(movieRoute);

        // Act
        // These input and lookup checks run in both rows. Only the valid request depends on the existing link.
        using var invalid = await client.PostAsJsonAsync(castRoute, new { Role = "" });
        using var missingActor = await client.PostAsJsonAsync($"{movieRoute}/actors/{actor.Id + 1}", new { Role = "Lead" });
        using var missingMovie = await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id + 1}/actors/{actor.Id}", new { Role = "Lead" });
        using var saved = await client.PostAsJsonAsync(castRoute, new { Role = "Lead" });
        using var duplicate = await client.PostAsJsonAsync(castRoute, new { Role = "Other" });
        var after = await client.GetFromJsonAsync<MovieDetailDto>(movieRoute);

        // Assert
        Assert.NotNull(before);
        var priorLink = before.Actors.SingleOrDefault(item => item.Id == actor.Id);
        Assert.Equal(existingLink, priorLink is not null);
        Assert.Null(priorLink?.Role);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingActor.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingMovie.StatusCode);
        Assert.Equal(existingLink ? HttpStatusCode.NoContent : HttpStatusCode.Created, saved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.NotNull(after);
        Assert.Equal("Lead", Assert.Single(after.Actors, item => item.Id == actor.Id).Role);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/details")]
    public async Task MovieCastJsonIncludesOnlyAssignedRoles(string routeSuffix)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        using var editor = CreateEditorApiClient(app);
        var movie = await AddMovieWithRelationsAsync(app);
        var actor = Assert.Single(movie.Actors);
        var detailsRoute = $"{MoviesRoute}/{movie.Id}{routeSuffix}";

        // Act
        var before = await client.GetFromJsonAsync<JsonElement>(detailsRoute);
        using var saved = await editor.PostAsJsonAsync($"{MoviesRoute}/{movie.Id}/actors/{actor.Id}", new { Role = "Lead" });
        var after = await client.GetFromJsonAsync<JsonElement>(detailsRoute);
        var actorJson = await client.GetFromJsonAsync<JsonElement>($"/api/actors/{actor.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        var castMember = Assert.Single(after.GetProperty("actors").EnumerateArray());
        Assert.False(Assert.Single(before.GetProperty("actors").EnumerateArray()).TryGetProperty("role", out _));
        Assert.Equal(actor.Id, castMember.GetProperty("id").GetInt32());
        Assert.Equal(actor.Name, castMember.GetProperty("name").GetString());
        Assert.Equal(actor.BirthYear, castMember.GetProperty("birthYear").GetInt32());
        Assert.Equal("Lead", castMember.GetProperty("role").GetString());
        Assert.Equal(ActorJsonProperties, actorJson.EnumerateObject().Select(property => property.Name).Order());
    }

    [Fact]
    public async Task PostMovieActorReturnsNotFoundWhenActorDisappearsBeforeInsert()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        var actor = new Actor { Name = "Amy Adams", BirthYear = 1974 };
        // Delete after lookup so this 404 exercises the insert's foreign-key failure.
        // An actor missing from the start would return 404 from the lookup.
        var deleteActor = new BeforeSave(async cancellationToken =>
        {
            await database.Actors.Where(candidate => candidate.Id == actor.Id).ExecuteDeleteAsync(cancellationToken);
        });
        using var app = await CreateAppAsync(factory, testDatabase, deleteActor);
        var movie = new Movie { Title = "Arrival", Year = 2016, Genres = { await FindGenreAsync(database, "Science fiction") }, Duration = 116 };
        database.AddRange(movie, actor);
        await database.SaveChangesAsync();
        using var client = CreateEditorApiClient(app);

        // Act
        using var response = await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id}/actors/{actor.Id}", new { Role = "Louise" });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await database.MovieActors.ToListAsync());
    }
}
