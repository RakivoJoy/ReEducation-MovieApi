using System;
using System.Linq;
using System.Threading.Tasks;
using System.Net;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;
using static MovieApi.IntegrationTests.BlazorFormTestClient;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies editor sign-in, sign-out, and access to movie forms.
/// </summary>
public class BlazorEditorSessionTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task LegacyEditorShortcutCannotCreateASession()
    {
        // Arrange. Old configuration must not enable an alternate sign-in path.
        using var app = factory.WithWebHostBuilder(builder => builder.UseSetting("DevelopmentAuth:Enabled", "true"));
        using var client = CreateClient(app, false);
        using var form = AntiforgeryForm(await client.GetStringAsync("/account/login"));

        // Act
        using var result = await client.PostAsync("/account/sign-in", form);

        // Assert
        Assert.DoesNotContain(result.Headers, header => header.Key == "Set-Cookie");
    }

    [Fact]
    public async Task LegacySessionCookieCannotOpenProtectedPages()
    {
        // Arrange. The previous cookie name is outside the Identity application scheme.
        using var client = CreateClient(factory, false);
        client.DefaultRequestHeaders.Add("Cookie", "__Host-MovieApi=obsolete");

        // Act
        using var response = await client.GetAsync("/movies/create");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Redirect)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task CreateFormRequiresAnEditorSession(bool signedIn, HttpStatusCode expectedStatus)
    {
        // Arrange
        using var client = CreateBrowserClient(factory, signedIn ? false : null);

        // Act
        using var response = await client.GetAsync("/movies/create");

        // Assert
        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task ViewerCannotSubmitMovieEdit()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        using var viewer = CreateBrowserClient(app, isEditor: false);
        var token = await GetFormTokenAsync(viewer, "/movies");
        using var form = MovieForm("edit-movie", "Viewer edit", token);

        using var response = await viewer.PostAsync($"/movies/{movie.Id}/edit", form);
        await using var database = testDatabase.CreateContext();
        var saved = await database.Movies.Include(item => item.Genres).SingleAsync(item => item.Id == movie.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(movie.Title, saved.Title);
        Assert.Equal(movie.Year, saved.Year);
        Assert.Equal(Assert.Single(movie.Genres).Name, Assert.Single(saved.Genres).Name);
        Assert.Equal(movie.Duration, saved.Duration);
    }
}
