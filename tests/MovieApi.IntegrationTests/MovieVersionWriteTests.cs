using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using MovieApi.DTOs;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies movie creation contracts and the resource URLs returned to clients.</summary>
public class MovieVersionWriteTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/api/movies")]
    [InlineData("/api/v1/movies")]
    public async Task AnonymousCreationReturnsAFollowableLocationInTheRequestedVersion(string route)
    {
        // Arrange. Classroom movie creation accepts anonymous requests.
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var payload = new { title = "Arrival", genres = new[] { "Drama" }, year = 2016, duration = 116 };

        // Act
        using var response = await client.PostAsJsonAsync(route, payload);

        // Assert
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        var created = Assert.IsType<MovieDto>(await response.Content.ReadFromJsonAsync<MovieDto>());
        var location = Assert.IsAssignableFrom<Uri>(response.Headers.Location);
        Assert.Equal($"{route}/{created.Id}", new Uri(client.BaseAddress!, location).AbsolutePath, ignoreCase: true);
        var movie = Assert.IsType<MovieDetailDto>(await client.GetFromJsonAsync<MovieDetailDto>(location));
        Assert.Equal(created.Id, movie.Id);
        Assert.Equal(payload.title, movie.Title);
        Assert.Equal(2016, movie.Year);
        Assert.Equal(116, movie.Duration);
    }
}
