using System;
using System.Threading.Tasks;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies sign-in and sign-out behavior through the Blazor host.</summary>
public class BlazorSignInTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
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
