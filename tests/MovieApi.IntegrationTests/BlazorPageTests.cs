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
        using var client = CreateClient(factory);

        // Act
        using var response = await client.GetAsync("/movies");
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<h1>Movie catalog</h1>", html, StringComparison.Ordinal);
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
