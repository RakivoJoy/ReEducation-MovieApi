using System.Net;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using MovieApi.Controllers;
using Xunit;

namespace MovieApi.IntegrationTests;

public class BlazorSignInTests(WebApplicationFactory<WeatherForecastController> factory)
    : IClassFixture<WebApplicationFactory<WeatherForecastController>>
{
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
