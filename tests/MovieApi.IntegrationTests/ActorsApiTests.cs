using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.DTOs;
using System;
using System.Net;
using System.Net.Http.Json;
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
        using var client = await CreateAdminApiClientAsync(app);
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
        using var client = await CreateAdminApiClientAsync(app);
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
