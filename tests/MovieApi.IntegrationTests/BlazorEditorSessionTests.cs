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
    public async Task LocalEditorCanSignInEditAMovieAndSignOut()
    {
        // Arrange. Entra IDs are present, so the local toggle must take precedence over the OIDC challenge.
        using var developmentFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("DevelopmentAuth:Enabled", "true");
            builder.UseSetting("EntraWeb:TenantId", "7faa5240-a562-430f-a2f7-faa4959079cd");
            builder.UseSetting("EntraWeb:ClientId", "5359b0a7-6a18-43c3-a20d-4701415ecfd0");
        });
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(developmentFactory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        using var client = CreateBrowserClient(app, isEditor: null, handleCookies: true);
        var editPath = $"/movies/{movie.Id}/edit";

        // Act
        using var signIn = await SignInAsLocalEditorAsync(client);
        var editPage = await client.GetStringAsync(editPath);
        using var editForm = MovieForm("edit-movie", "Edited locally", ReadAntiforgeryToken(editPage));
        using var edited = await client.PostAsync(editPath, editForm);
        using var signOutForm = AntiforgeryForm(editPage);
        using var signedOut = await client.PostAsync("/account/sign-out", signOutForm);
        using var afterSignOut = await client.GetAsync(editPath);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
        Assert.Equal("/movies", signIn.Headers.Location?.OriginalString);
        Assert.Contains("Local catalog editor", editPage, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, signedOut.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, afterSignOut.StatusCode);
        Assert.Contains("/account/sign-in", afterSignOut.Headers.Location?.OriginalString, StringComparison.Ordinal);
        await using var database = testDatabase.CreateContext();
        Assert.Equal("Edited locally", (await database.Movies.SingleAsync()).Title);
    }

    [Fact]
    public async Task LocalEditorCookieIsRejectedAfterDisablingTheToggle()
    {
        // Arrange. Both hosts can decrypt the same cookie, as with a restart using the existing keys.
        var protection = new EphemeralDataProtectionProvider();
        using var developmentFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("DevelopmentAuth:Enabled", "true");
            builder.ConfigureTestServices(services => services.AddSingleton<IDataProtectionProvider>(protection));
        });
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(developmentFactory, testDatabase);
        using var browser = CreateBrowserClient(app, isEditor: null, handleCookies: true);
        using var signIn = await SignInAsLocalEditorAsync(browser);
        var cookie = Assert.Single(signIn.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-MovieApi=", StringComparison.Ordinal)).Split(';')[0];

        using var disabledApp = developmentFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("DevelopmentAuth:Enabled", "false"));
        using var restartedBrowser = CreateBrowserClient(disabledApp, isEditor: null);
        var options = disabledApp.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        Assert.NotNull(options.TicketDataFormat.Unprotect(cookie[(cookie.IndexOf('=') + 1)..]));
        restartedBrowser.DefaultRequestHeaders.Add("Cookie", cookie);

        // Act
        using var response = await restartedBrowser.GetAsync("/movies/create");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/sign-in", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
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
