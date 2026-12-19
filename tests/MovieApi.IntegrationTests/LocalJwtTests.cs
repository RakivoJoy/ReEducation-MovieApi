using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Exercises local bearer validation through the application with ephemeral test credentials.
/// </summary>
public class LocalJwtTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly byte[] key = RandomNumberGenerator.GetBytes(32);

    private WebApplicationFactory<Program> LocalApp() => factory.WithWebHostBuilder(builder =>
    {
        builder.UseSetting("AuthMode", "Practice");
        builder.UseSetting("Authentication:Schemes:Practice:SigningKeys:0:Value", Convert.ToBase64String(key));
    });

    private string Token(string scenario, params string[] permissions)
    {
        var now = DateTime.UtcNow;
        var signingKey = scenario == "signature" ? RandomNumberGenerator.GetBytes(32) : key;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = scenario == "issuer" ? "other" : "dotnet-user-jwts",
            Audience = scenario == "audience" ? "other" : "movie-api",
            NotBefore = now.AddHours(-1),
            Expires = scenario == "expired" ? now.AddMinutes(-1) : now.AddMinutes(5),
            Claims = new System.Collections.Generic.Dictionary<string, object>() { ["permission"] = permissions, ["role"] = "Moderator" },
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(signingKey), SecurityAlgorithms.HmacSha256)
        });
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("signature")]
    [InlineData("expired")]
    [InlineData("external")]
    [InlineData("valid")]
    public async Task PatchValidatesLocalToken(string scenario)
    {
        using var app = LocalApp();
        using var client = MovieApiTestHost.CreateClient(app);
        if (scenario != "missing")
        {
            var token = scenario == "external" ? CatalogTestTokens.Create() : Token(scenario);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await client.PatchAsync("/api/movies/1", null);

        Assert.Equal(scenario == "valid" ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task EntraRejectsLocalToken()
    {
        using var client = MovieApiTestHost.CreateClient(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("valid"));

        using var response = await client.PatchAsync("/api/movies/1", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
