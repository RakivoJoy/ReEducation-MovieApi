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
        // Keep the Moderator role constant so only the supplied permissions can grant access.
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
        // Arrange
        using var app = LocalApp();
        using var client = MovieApiTestHost.CreateClient(app);
        if (scenario != "missing")
        {
            var token = scenario == "external" ? CatalogTestTokens.Create() : Token(scenario);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        // Act
        using var response = await client.PatchAsync("/api/movies/1", new StringContent("[]", null, "application/json-patch+json"));

        // Assert
        // A valid token with no write grant authenticates (403). Invalid credentials fail earlier (401).
        Assert.Equal(scenario == "valid" ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task EntraRejectsLocalToken()
    {
        // Arrange
        using var client = MovieApiTestHost.CreateClient(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("valid"));

        // Act
        using var response = await client.PatchAsync("/api/movies/1", null);

        // Assert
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
        // Arrange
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
            // Arrange each permission set against the same disposable catalog.
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method == "PATCH")
                request.Content = new StringContent("[]", null, "application/json-patch+json");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token("valid", permissions));

            // Act
            using var response = await client.SendAsync(request);

            // Assert. Empty bodies and missing records let us detect when authorization passed
            // without having to create valid data for every controller action.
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
        // Arrange
        await using var database = new SqlServerTestDatabase();
        using var app = LocalApp().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync();
        var movie = await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        using var client = MovieApiTestHost.CreateClient(app);
        var path = $"/api/movies/{movie.Id}";

        // Act
        using var anonymous = await client.DeleteAsync(path);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("valid", "catalog.write"));
        using var denied = await client.DeleteAsync(path);
        client.DefaultRequestHeaders.Authorization = null;
        using var read = await client.GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task ReviewCreationDocumentsActualSuccessAndErrorResponses()
    {
        // Arrange
        using var app = LocalApp();
        using var client = MovieApiTestHost.CreateClient(app);

        // Act
        using var document = System.Text.Json.JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var responses = document.RootElement.GetProperty("paths").GetProperty("/api/movies/{movieId}/reviews")
            .GetProperty("post").GetProperty("responses");

        // Assert. Swagger previously showed a misleading 200 and an undocumented 401.
        Assert.False(responses.TryGetProperty("200", out _));
        var created = responses.GetProperty("201");
        Assert.True(created.GetProperty("headers").TryGetProperty("Location", out _));
        Assert.True(created.GetProperty("content").TryGetProperty("application/json", out _));
        foreach (var status in new[] { "400", "401", "403", "404", "409" })
            Assert.True(responses.TryGetProperty(status, out _), status);
    }

    [Theory]
    [InlineData("v1")]
    [InlineData("v2")]
    public async Task SwaggerRequiresBearerOnlyForWrites(string version)
    {
        // Arrange
        using var app = LocalApp();
        using var client = MovieApiTestHost.CreateClient(app);

        // Act
        using var document = System.Text.Json.JsonDocument.Parse(await client.GetStringAsync($"/openapi/{version}.json"));

        // Assert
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
                        // Swagger must use JSON Patch or the server rejects the request with 415.
                        var content = operation.Value.GetProperty("requestBody").GetProperty("content");
                        Assert.Equal("application/json-patch+json", Assert.Single(content.EnumerateObject()).Name);
                    }
                    var responses = operation.Value.GetProperty("responses");
                    Assert.True(responses.TryGetProperty("401", out _));
                    Assert.True(responses.TryGetProperty("403", out _));
                    Assert.False(responses.TryGetProperty("200", out _));
                    if (responses.TryGetProperty("204", out var empty))
                        Assert.False(empty.TryGetProperty("content", out _));
                    if (responses.TryGetProperty("201", out var created) && created.TryGetProperty("content", out _))
                        Assert.True(created.GetProperty("headers").TryGetProperty("Location", out _));
                    writes++;
                }
            }
        }
        // Prevent an empty or incomplete document from passing the loop above.
        Assert.True(writes > 0 && reads > 0);
    }
}
