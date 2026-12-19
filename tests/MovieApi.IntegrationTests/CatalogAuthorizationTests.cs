using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies catalog API validation and bearer editor authorization.</summary>
public class CatalogAuthorizationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // TODO: Remove Skip when the catalog write actions require the ApiCatalogEditor policy again.
    [Theory(Skip = "Bearer authorization is disabled for classroom API writes.")]
    [InlineData("POST", "/api/movies")]
    [InlineData("PUT", "/api/movies/1")]
    [InlineData("DELETE", "/api/movies/1")]
    [InlineData("POST", "/api/actors")]
    [InlineData("PUT", "/api/actors/1")]
    [InlineData("POST", "/api/movies/1/actors/2")]
    [InlineData("POST", "/api/movies/1/reviews")]
    [InlineData("DELETE", "/api/reviews/1")]
    public async Task CatalogWriteRejectsRequestsWithoutABearerToken(string method, string uri)
    {
        // Arrange
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), uri);

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, header => header.Scheme == "Bearer");
    }

    // TODO: Remove Skip when the catalog write actions require the ApiCatalogEditor policy again.
    [Theory(Skip = "Bearer authorization is disabled for classroom API writes.")]
    [InlineData(null, "Catalog.Editor", false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Read Catalog.Write.All", "Catalog.Editor", false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Write", null, false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Write", "Catalog.Editor", true, HttpStatusCode.Unauthorized)]
    [InlineData("Catalog.Read Catalog.Write", "Catalog.Editor", false, HttpStatusCode.BadRequest)]
    public async Task MovieWriteRequiresExpectedAudienceScopeAndRole(
        string? scope, string? role, bool wrongAudience, HttpStatusCode expectedStatus)
    {
        // Arrange. An invalid movie gives 400 only after authorization allows the controller action.
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(CatalogTestTokens.ConfigureBearer));
        using var client = CreateClient(app);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            CatalogTestTokens.Create(scope, role, wrongAudience));

        // Act
        using var response = await client.PostAsJsonAsync(MoviesRoute, new { title = "" });

        // Assert
        Assert.Equal(expectedStatus, response.StatusCode);
        if (expectedStatus == HttpStatusCode.BadRequest)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Theory]
    [InlineData("POST", "/api/movies")]
    [InlineData("PUT", "/api/movies/1")]
    [InlineData("POST", "/api/actors")]
    [InlineData("PUT", "/api/actors/1")]
    [InlineData("POST", "/api/movies/1/actors/2")]
    [InlineData("POST", "/api/movies/1/reviews")]
    public async Task AnonymousCatalogWritesStillValidateInput(string method, string uri)
    {
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), uri)
        {
            Content = JsonContent.Create(new { })
        };

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}

/// <summary>Verifies sign-in and sign-out behavior through the Blazor host.</summary>
public class BlazorSignInTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("Development", "false")]
    [InlineData("Production", "true")]
    [InlineData("Staging", "true")]
    public async Task LocalSignInRouteRequiresDevelopmentAndTheToggle(string environment, string enabled)
    {
        // Arrange
        using var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("DevelopmentAuth:Enabled", enabled);
        });
        using var client = CreateClient(app);

        // Act
        using var response = await client.PostAsync("/account/sign-in", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task LocalSignInRejectsPostsWithoutAnAntiforgeryToken()
    {
        // Arrange
        using var app = factory.WithWebHostBuilder(builder => builder.UseSetting("DevelopmentAuth:Enabled", "true"));
        using var client = CreateClient(app);

        // Act
        using var response = await client.PostAsync("/account/sign-in", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public async Task BrowserEditorPolicyRequiresAnAuthenticatedUserWithTheEditorRole(
        bool authenticated, bool editor, bool allowed)
    {
        // Arrange
        using var scope = factory.Services.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        Claim[] claims = editor ? [new Claim("roles", "Catalog.Editor")] : [];
        var identity = new ClaimsIdentity(claims, authenticated ? "Cookies" : null, "name", "roles");

        // Act
        var result = await authorization.AuthorizeAsync(new ClaimsPrincipal(identity), "BrowserCatalogEditor");

        // Assert
        Assert.Equal(allowed, result.Succeeded);
    }

    [Fact]
    public async Task SignOutRejectsAnAuthenticatedPostWithoutAntiforgeryToken()
    {
        // Arrange. Use a protected test ticket to exercise the real cookie handler.
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "Test Editor")], scheme);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), scheme);
        client.DefaultRequestHeaders.Add("Cookie", $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}");

        // Act
        using var response = await client.PostAsync("/account/sign-out", content: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task SignInChallengesWithAuthorizationCodeAndPkce()
    {
        // Arrange
        using var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("DevelopmentAuth:Enabled", "false");
            // Microsoft.Identity.Web installs a process-wide IdentityModel logger. A later token
            // validation can outlive this test host and write to its disposed Windows Event Log.
            builder.ConfigureLogging(logging => logging.ClearProviders().AddDebug());
            builder.UseSetting("EntraWeb:Instance", "https://login.microsoftonline.com/");
            builder.UseSetting("EntraWeb:TenantId", "7faa5240-a562-430f-a2f7-faa4959079cd");
            builder.UseSetting("EntraWeb:ClientId", "5359b0a7-6a18-43c3-a20d-4701415ecfd0");
            builder.ConfigureTestServices(services =>
                services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
                {
                    // Fixed discovery data lets the real OIDC handler build a challenge without a live tenant.
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                        new OpenIdConnectConfiguration
                        {
                            AuthorizationEndpoint = "https://login.example.test/authorize"
                        });
                }));
        });
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        // Act
        using var response = await client.GetAsync("/account/sign-in");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = Assert.IsType<Uri>(response.Headers.Location, exactMatch: false);
        Assert.Equal("login.example.test", location.Host);
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal("code", query["response_type"].ToString());
        Assert.Equal("S256", query["code_challenge_method"].ToString());
        Assert.False(string.IsNullOrEmpty(query["code_challenge"]));
        Assert.Equal("https://localhost/signin-oidc", query["redirect_uri"].ToString());
    }
}
