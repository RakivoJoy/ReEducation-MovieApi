using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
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
    [InlineData("/api/v2/movies")]
    public async Task AuthorizedCreationReturnsAFollowableLocationInTheRequestedVersion(string route)
    {
        // Arrange. Classroom movie creation accepts anonymous requests.
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        const string title = "Arrival";
        object payload = route == "/api/v2/movies"
            ? new { title, genres = new[] { "Drama" }, release = new { year = 2016, duration = 116 } }
            : new { title, genres = new[] { "Drama" }, year = 2016, duration = 116 };

        // Act
        using var response = await client.PostAsJsonAsync(route, payload);

        // Assert
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        var created = Assert.IsType<MovieDto>(await response.Content.ReadFromJsonAsync<MovieDto>());
        var location = Assert.IsAssignableFrom<Uri>(response.Headers.Location);
        Assert.Equal($"{route}/{created.Id}", new Uri(client.BaseAddress!, location).AbsolutePath, ignoreCase: true);
        var movie = Assert.IsType<MovieDetailDto>(await client.GetFromJsonAsync<MovieDetailDto>(location));
        Assert.Equal(created.Id, movie.Id);
        Assert.Equal(title, movie.Title);
        Assert.Equal(2016, movie.Year);
        Assert.Equal(116, movie.Duration);
    }

    [Theory]
    [InlineData("""{"title":"Arrival","genres":["Drama"],"year":2016,"duration":116}""")]
    [InlineData("""{"title":"Arrival","genres":["Drama"],"release":null}""")]
    [InlineData("""{"title":"Arrival","genres":["Drama"],"release":{"duration":116}}""")]
    [InlineData("""{"title":"Arrival","genres":["Drama"],"release":{"year":2016}}""")]
    [InlineData("""{"title":"Arrival","genres":["Drama"],"release":{"year":1887,"duration":116}}""")]
    [InlineData("""{"title":"Arrival","genres":["Drama"],"release":{"year":2016,"duration":0}}""")]
    public async Task V2RejectsMissingOrInvalidReleaseInformation(string payload)
    {
        using var app = factory.WithWebHostBuilder(CatalogTestTokens.ConfigurePractice);
        using var client = CreateEditorApiClient(app);
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");

        using var response = await client.PostAsync("/api/v2/movies", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task V2RejectsATitleAlreadyCreatedThroughV1()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        var genres = new[] { "Drama" };
        using var first = await client.PostAsJsonAsync("/api/v1/movies",
            new { title = "Arrival", genres, year = 2016, duration = 116 });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // Act
        using var duplicate = await client.PostAsJsonAsync("/api/v2/movies",
            new { title = "Arrival", genres, release = new { year = 2016, duration = 116 } });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }
}
