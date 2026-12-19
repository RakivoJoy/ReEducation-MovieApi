using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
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
            Claims = new System.Collections.Generic.Dictionary<string, object>() { ["scope"] = permissions, ["role"] = "Moderator" },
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

        using var response = await client.PatchAsync("/api/movies/1", new StringContent("[]", null, "application/json-patch+json"));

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

    [Theory]
    [InlineData("POST", "/api/movies", "catalog.write")]
    [InlineData("POST", "/api/v1/movies", "catalog.write")]
    [InlineData("POST", "/api/v2/movies", "catalog.write")]
    [InlineData("PUT", "/api/movies/1", "catalog.write")]
    [InlineData("PATCH", "/api/movies/1", "catalog.write")]
    [InlineData("POST", "/api/actors", "catalog.write")]
    [InlineData("PUT", "/api/actors/1", "catalog.write")]
    [InlineData("POST", "/api/movies/1/actors/2", "catalog.write")]
    [InlineData("POST", "/api/movies/1/reviews", "reviews.create")]
    [InlineData("DELETE", "/api/reviews/1", "reviews.delete")]
    [InlineData("DELETE", "/api/movies/1", "movies.delete")]
    public async Task WritesRequireTheSpecificPermission(string method, string path, string required)
    {
        await using var database = new SqlServerTestDatabase();
        using var app = LocalApp().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync();
        using var client = MovieApiTestHost.CreateClient(app);
        string[][] grants = [[], ["reviews.create"], ["reviews.create", "reviews.delete", "catalog.write"],
            ["reviews.create", "reviews.delete", "catalog.write", "movies.delete"]];

        foreach (var permissions in grants)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method == "PATCH")
                request.Content = new StringContent("[]", null, "application/json-patch+json");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token("valid", permissions));

            using var response = await client.SendAsync(request);

            if (Array.IndexOf(permissions, required) < 0)
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            else
                Assert.Contains(response.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.NotFound,
                    HttpStatusCode.UnsupportedMediaType, HttpStatusCode.NoContent });
        }
    }

    [Fact]
    public async Task DeniedDeletePreservesAPubliclyReadableMovie()
    {
        await using var database = new SqlServerTestDatabase();
        using var app = LocalApp().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync();
        var movie = await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        using var client = MovieApiTestHost.CreateClient(app);
        var path = $"/api/movies/{movie.Id}";

        using var anonymous = await client.DeleteAsync(path);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("valid", "catalog.write"));
        using var denied = await client.DeleteAsync(path);
        client.DefaultRequestHeaders.Authorization = null;
        using var read = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Theory]
    [InlineData("v1")]
    [InlineData("v2")]
    public async Task SwaggerRequiresBearerOnlyForWrites(string version)
    {
        using var app = LocalApp();
        using var client = MovieApiTestHost.CreateClient(app);

        using var document = System.Text.Json.JsonDocument.Parse(await client.GetStringAsync($"/openapi/{version}.json"));

        var root = document.RootElement;
        var scheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        var writes = 0;
        var reads = 0;
        foreach (var path in root.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in path.Value.EnumerateObject())
            {
                if (operation.Name == "get")
                {
                    Assert.False(operation.Value.TryGetProperty("security", out _));
                    reads++;
                }
                else if (operation.Name is "post" or "put" or "delete" or "patch")
                {
                    Assert.True(operation.Value.GetProperty("security")[0].TryGetProperty("Bearer", out _));
                    if (operation.Name == "patch")
                    {
                        var content = operation.Value.GetProperty("requestBody").GetProperty("content");
                        Assert.Equal("application/json-patch+json", Assert.Single(content.EnumerateObject()).Name);
                    }
                    writes++;
                }
            }
        }
        Assert.True(writes > 0 && reads > 0);
    }
}
