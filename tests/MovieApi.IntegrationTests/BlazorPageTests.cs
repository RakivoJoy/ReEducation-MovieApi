using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using MovieApi.Controllers;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

public class BlazorPageTests(WebApplicationFactory<WeatherForecastController> factory)
    : IClassFixture<WebApplicationFactory<WeatherForecastController>>
{
    [Fact]
    public async Task MoviesRouteRendersRazorPageAsHtml()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);

        // Act
        using var response = await client.GetAsync("/movies");
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<h1>Movie catalog</h1>", html, StringComparison.Ordinal);
        Assert.Contains("The movie catalog is empty.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MoviesRouteRendersCatalogFields()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var html = await client.GetStringAsync("/movies");

        // Assert
        Assert.Contains($"href=\"/movies/{movie.Id}\">{movie.Title}", html, StringComparison.Ordinal);
        Assert.Contains(movie.Genre, html, StringComparison.Ordinal);
        Assert.Contains("<td>2016</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td>116</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DetailRouteShowsRelatedDataAndReturnsNotFoundForMissingMovie()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var html = await client.GetStringAsync($"/movies/{movie.Id}");
        using var missing = await client.GetAsync("/movies/0");

        // Assert
        Assert.Contains($"<h1>{movie.Title}</h1>", html, StringComparison.Ordinal);
        Assert.Contains("A linguist makes first contact.", html, StringComparison.Ordinal);
        Assert.Contains("Amy Adams", html, StringComparison.Ordinal);
        Assert.Contains("Thoughtful", html, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task DevelopmentRootStillOpensSwagger()
    {
        // Arrange
        using var client = CreateClient(factory);

        // Act
        using var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/swagger/index.html", response.RequestMessage?.RequestUri?.AbsolutePath);
    }
}
