using Microsoft.AspNetCore.WebUtilities;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Security;
using Xunit;
using static MovieApi.IntegrationTests.BlazorFormTestClient;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Exercises the browser session against the real Identity store and server-side form policies.
/// </summary>
public class IdentityLoginTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("User", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("Moderator", HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK, HttpStatusCode.OK)]
    public async Task BrowserChecksPermissionsAndRejectsCookieForApi(string role, HttpStatusCode edit, HttpStatusCode delete)
    {
        await using var database = new SqlServerTestDatabase();
        using var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString);
            builder.UseSetting("AuthMode", "Identity");
            builder.UseSetting("DevelopmentAuth:Enabled", "true");
        });
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await using var catalog = database.CreateContext();
        await catalog.Database.MigrateAsync();
        var movie = await AddMovieWithRelationsAsync(app);
        await services.GetRequiredService<AccountDbContext>().Database.MigrateAsync();
        await services.GetRequiredService<AccountRoles>().SeedAsync();
        await LocalIssuer.RegisterSwaggerAsync(services);
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "aZ7!";
        var user = new IdentityUser("example");
        Assert.True((await users.CreateAsync(user, password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        using var client = CreateClient(app, false);
        var path = $"/movies/{movie.Id}";

        var login = await client.GetStringAsync("/account/login");
        Assert.DoesNotContain("Sign in as local editor", login);
        using var rejected = await client.PostAsync("/account/sign-in", null);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        using var response = await LoginAsync(client, login, password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var page = await client.GetStringAsync(path);

        Assert.Contains("example", page);
        Assert.Equal(edit == HttpStatusCode.OK, page.Contains("Edit movie", StringComparison.Ordinal));
        Assert.Equal(delete == HttpStatusCode.OK, page.Contains("Delete movie", StringComparison.Ordinal));
        Assert.Equal(edit, (await client.GetAsync(path + "/edit")).StatusCode);
        Assert.Equal(edit, (await client.GetAsync(path + "/cast/edit")).StatusCode);
        Assert.Equal(delete, (await client.GetAsync(path + "/delete")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api" + path)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/account/sign-out", null)).StatusCode);

        using var api = CreateClient(app, false);
        var token = await GetAccessTokenAsync(client);
        var jwt = new JsonWebToken(token);
        Assert.Equal("at+jwt", jwt.Typ);
        Assert.Contains("movie-api", jwt.Audiences);
        Assert.Equal(TimeSpan.FromMinutes(5), jwt.ValidTo - jwt.IssuedAt);
        Assert.DoesNotContain(jwt.Claims, claim => claim.Type.Contains("SecurityStamp", StringComparison.Ordinal));
        var settings = services.GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue;
        var now = DateTime.UtcNow;
        string InvalidToken(string scenario) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = scenario == "issuer" ? "https://other.invalid/" : jwt.Issuer,
            Audience = scenario == "audience" ? "swagger" : "movie-api",
            TokenType = scenario == "identity" ? "JWT" : "at+jwt",
            NotBefore = now.AddHours(-1),
            Expires = scenario == "expired" ? now.AddMinutes(-1) : now.AddMinutes(5),
            SigningCredentials = scenario == "practice"
                ? new SigningCredentials(new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)), SecurityAlgorithms.HmacSha256)
                : settings.SigningCredentials[0],
            Claims = new Dictionary<string, object> { ["sub"] = user.Id }
        });
        foreach (var scenario in new[] { "issuer", "audience", "expired", "identity", "practice" })
        {
            api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", InvalidToken(scenario));
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.DeleteAsync("/api/movies/99999")).StatusCode);
        }
        api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var expectedEdit = role == "User" ? HttpStatusCode.Forbidden : HttpStatusCode.UnsupportedMediaType;
        foreach (var endpoint in new[] { "/api/movies", "/api/v1/movies", "/api/v2/movies",
            "/api/actors", "/api/movies/1/actors/2" })
        {
            using var invalid = await api.PostAsync(endpoint, null);
            Assert.Equal(expectedEdit, invalid.StatusCode);
        }
        foreach (var endpoint in new[] { "/api/movies/1", "/api/actors/1" })
            Assert.Equal(expectedEdit, (await api.PutAsync(endpoint, null)).StatusCode);
        using var patch = new StringContent("[]", null, "application/json-patch+json");
        Assert.Equal(role == "User" ? HttpStatusCode.Forbidden : HttpStatusCode.BadRequest,
            (await api.PatchAsync("/api/movies/1", patch)).StatusCode);
        Assert.Equal(role == "Admin" ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden,
            (await api.DeleteAsync("/api/movies/99999")).StatusCode);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await api.PostAsync("/api/movies/1/reviews", null)).StatusCode);
        Assert.Equal(role == "User" ? HttpStatusCode.Forbidden : HttpStatusCode.NotFound,
            (await api.DeleteAsync("/api/reviews/99999")).StatusCode);

        Assert.True((await users.RemoveFromRoleAsync(user, role)).Succeeded);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path + "/edit")).StatusCode);
        // An issued access token keeps its claims until expiry. A fresh code exchange reads current grants.
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await api.PostAsync("/api/movies/1/reviews", null)).StatusCode);
        api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await GetAccessTokenAsync(client));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.PostAsync("/api/movies/1/reviews", null)).StatusCode);
        using var form = AntiforgeryForm(await client.GetStringAsync(path));
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/account/sign-out", form)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync(path + "/edit")).StatusCode);

        var anonymous = await client.GetStringAsync("/account/login");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await LoginAsync(client, anonymous, "wrong");
            Assert.Equal(HttpStatusCode.Redirect, failed.StatusCode);
        }
        using var locked = await LoginAsync(client, anonymous, password);
        Assert.Contains("failed", locked.Headers.Location?.OriginalString);
    }

    private static async Task<string> GetAccessTokenAsync(HttpClient client)
    {
        const string callback = "https://localhost:7062/swagger/oauth2-redirect.html";
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var url = QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = "swagger", ["response_type"] = "code", ["redirect_uri"] = callback,
            ["scope"] = "movie-api", ["code_challenge"] = challenge, ["code_challenge_method"] = "S256"
        });
        using var result = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
        var query = QueryHelpers.ParseQuery(result.Headers.Location!.Query);
        Assert.True(query.ContainsKey("code"));
        using var exchange = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = "swagger", ["grant_type"] = "authorization_code", ["redirect_uri"] = callback,
            ["code"] = query["code"].ToString(), ["code_verifier"] = verifier
        });
        using var response = await client.PostAsync("/connect/token", exchange);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!response.IsSuccessStatusCode)
        {
            var error = body.RootElement.GetProperty("error");
            var description = body.RootElement.GetProperty("error_description");
            Assert.Fail($"OAuth error {error} ({description}) {body.RootElement.GetProperty("error_uri")}");
        }
        Assert.False(body.RootElement.TryGetProperty("id_token", out _));
        return body.RootElement.GetProperty("access_token").GetString()!;
    }

    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string html, string password)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ReadAntiforgeryToken(html),
            ["username"] = "example",
            ["password"] = password,
            ["role"] = "Admin"
        });
        return await client.PostAsync("/account/sign-in", form);
    }
}
