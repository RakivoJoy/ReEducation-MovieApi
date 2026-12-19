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
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001",
    Justification = "xUnit v2 awaits IAsyncLifetime.DisposeAsync after each case to release the host and database.")]
public class IdentityLoginTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    // xUnit creates a new instance per case. Each login gets an independent cookie jar and database.
    private SqlServerTestDatabase database = null!;
    private readonly string password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "aZ7!";
    private readonly IdentityUser user = new("example");
    private WebApplicationFactory<Program> app = null!;
    private HttpClient client = null!;
    private string path = null!;

    public async Task InitializeAsync()
    {
        database = new SqlServerTestDatabase();
        app = factory.WithWebHostBuilder(builder =>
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
        Assert.True((await users.CreateAsync(user, password)).Succeeded);
        client = CreateClient(app, false);
        path = $"/movies/{movie.Id}";
    }

    public async Task DisposeAsync()
    {
        client?.Dispose();
        if (app is not null)
            await app.DisposeAsync();
        if (database is not null)
            await database.DisposeAsync();
    }

    private async Task SignInAsync(string role)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var account = (await users.FindByIdAsync(user.Id))!;
        Assert.True((await users.AddToRoleAsync(account, role)).Succeeded);
        var login = await client.GetStringAsync("/account/login");
        using var response = await LoginAsync(client, login, password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Theory]
    [InlineData("User", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("Moderator", HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK, HttpStatusCode.OK)]
    public async Task BrowserControlsMatchServerPermissions(string role, HttpStatusCode edit, HttpStatusCode delete)
    {
        // Arrange
        await SignInAsync(role);

        // Act. Direct navigation exercises the server even when Blazor hides a link.
        var page = await client.GetStringAsync(path);
        using var movieEdit = await client.GetAsync(path + "/edit");
        using var castEdit = await client.GetAsync(path + "/cast/edit");
        using var movieDelete = await client.GetAsync(path + "/delete");

        // Assert
        Assert.Contains("example", page);
        Assert.Equal(edit == HttpStatusCode.OK, page.Contains("Edit movie", StringComparison.Ordinal));
        Assert.Equal(delete == HttpStatusCode.OK, page.Contains("Delete movie", StringComparison.Ordinal));
        Assert.Equal(edit, movieEdit.StatusCode);
        Assert.Equal(edit, castEdit.StatusCode);
        Assert.Equal(delete, movieDelete.StatusCode);
    }

    [Fact]
    public async Task OnlyAuthenticatedClientsCanRequestAnAntiforgeryToken()
    {
        // Arrange
        using var visitor = CreateClient(app, false);
        await SignInAsync("User");

        // Act
        using var anonymous = await visitor.GetAsync("/api/antiforgery");
        using var signedIn = await client.GetAsync("/api/antiforgery");

        // Assert. A request token is tied to this session and must never be cached.
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        Assert.True(signedIn.Headers.CacheControl?.NoStore);
        Assert.NotEmpty(await signedIn.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("different-session")]
    public async Task CookieWritesRequireMatchingAntiforgeryToken(string scenario)
    {
        // Arrange. Even a second login for the same account has a separate antiforgery cookie.
        await SignInAsync("Admin");
        using var other = CreateClient(app, false);
        using var login = await LoginAsync(other, await other.GetStringAsync("/account/login"), password);
        var token = await client.GetStringAsync("/api/antiforgery");
        if (scenario == "different-session")
            client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await other.GetStringAsync("/api/antiforgery"));

        // Act
        using var denied = await client.DeleteAsync("/api" + path);
        using var preserved = await client.GetAsync("/api" + path);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
        using var allowed = await client.DeleteAsync("/api" + path);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
        Assert.Equal(HttpStatusCode.OK, preserved.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
    }

    [Fact]
    public async Task SessionChangesRequireAntiforgeryTokens()
    {
        // Arrange
        var login = await client.GetStringAsync("/account/login");

        // Act
        using var signIn = await client.PostAsync("/account/sign-in", null);
        await SignInAsync("User");
        using var signOut = await client.PostAsync("/account/sign-out", null);

        // Assert
        Assert.DoesNotContain("Sign in as local editor", login);
        Assert.Equal(HttpStatusCode.BadRequest, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, signOut.StatusCode);
    }

    [Fact]
    public async Task SwaggerReceivesShortLivedApiTokenWithoutSecurityStamp()
    {
        // Arrange
        await SignInAsync("User");

        // Act
        var token = await GetAccessTokenAsync(client);

        // Assert. Identity's security stamp must stay on the server.
        var jwt = new JsonWebToken(token);
        Assert.Equal("at+jwt", jwt.Typ);
        Assert.Contains("movie-api", jwt.Audiences);
        Assert.Equal(TimeSpan.FromMinutes(5), jwt.ValidTo - jwt.IssuedAt);
        Assert.DoesNotContain(jwt.Claims, claim => claim.Type.Contains("SecurityStamp", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("expired")]
    [InlineData("identity")]
    [InlineData("practice")]
    public async Task ApiRejectsInvalidCredentials(string scenario)
    {
        // Arrange. Vary one token property at a time using this host's issuer and credentials.
        await SignInAsync("Admin");
        using var api = CreateClient(app, false);
        var jwt = new JsonWebToken(await GetAccessTokenAsync(client));
        var settings = app.Services.GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue;
        var now = DateTime.UtcNow;
        var invalidToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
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
        api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", invalidToken);

        // Act
        using var response = await api.DeleteAsync("/api/movies/99999");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("User")]
    [InlineData("Moderator")]
    [InlineData("Admin")]
    public async Task SessionEnforcesPermissionsAcrossCatalogRoutes(string role)
    {
        // Arrange
        await SignInAsync(role);
        var api = client;
        api.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await client.GetStringAsync("/api/antiforgery"));
        using var patch = new StringContent("[]", null, "application/json-patch+json");
        var writes = new Dictionary<string, HttpStatusCode>();

        // Act. Invalid bodies and absent records exercise authorization without modifying the catalog.
        foreach (var endpoint in new[] { "/api/movies", "/api/v1/movies", "/api/v2/movies",
            "/api/actors", "/api/movies/1/actors/2" })
        {
            using var response = await api.PostAsync(endpoint, null);
            writes.Add(endpoint, response.StatusCode);
        }
        foreach (var endpoint in new[] { "/api/movies/1", "/api/actors/1" })
        {
            using var response = await api.PutAsync(endpoint, null);
            writes.Add(endpoint, response.StatusCode);
        }
        using var edit = await api.PatchAsync("/api/movies/1", patch);
        using var delete = await api.DeleteAsync("/api/movies/99999");
        using var review = await api.PostAsync("/api/movies/1/reviews", null);
        using var moderate = await api.DeleteAsync("/api/reviews/99999");

        // Assert. Only authorized requests reach body validation (400/415) or record lookup (404).
        var expectedEdit = role == "User" ? HttpStatusCode.Forbidden : HttpStatusCode.UnsupportedMediaType;
        Assert.All(writes, write => Assert.Equal(expectedEdit, write.Value));
        Assert.Equal(role == "User" ? HttpStatusCode.Forbidden : HttpStatusCode.BadRequest, edit.StatusCode);
        Assert.Equal(role == "Admin" ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden, delete.StatusCode);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, review.StatusCode);
        Assert.Equal(role == "User" ? HttpStatusCode.Forbidden : HttpStatusCode.NotFound, moderate.StatusCode);
    }

    [Fact]
    public async Task RoleRemovalChangesBrowserAndApiPermissions()
    {
        // Arrange
        await SignInAsync("Moderator");
        var api = client;
        api.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await client.GetStringAsync("/api/antiforgery"));
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var account = (await users.FindByIdAsync(user.Id))!;

        // Act
        var removal = await users.RemoveFromRoleAsync(account, "Moderator");
        using var browser = await client.GetAsync(path + "/edit");
        using var review = await api.PostAsync("/api/movies/1/reviews", null);

        // Assert. Both paths refresh the same session's permissions.
        Assert.True(removal.Succeeded);
        Assert.Equal(HttpStatusCode.Forbidden, browser.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, review.StatusCode);
    }

    [Fact]
    public async Task SignOutRequiresFreshLoginForProtectedPages()
    {
        // Arrange
        await SignInAsync("Moderator");
        using var form = AntiforgeryForm(await client.GetStringAsync(path));

        // Act
        using var logout = await client.PostAsync("/account/sign-out", form);
        using var edit = await client.GetAsync(path + "/edit");
        using var api = await client.DeleteAsync("/api" + path);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, api.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
    }

    [Fact]
    public async Task FiveFailedAttemptsLockOutTheCorrectPassword()
    {
        // Arrange
        var login = await client.GetStringAsync("/account/login");
        var attempts = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await LoginAsync(client, login, "wrong");
            attempts.Add(failed.StatusCode);
        }
        using var locked = await LoginAsync(client, login, password);

        // Assert
        Assert.All(attempts, status => Assert.Equal(HttpStatusCode.Redirect, status));
        Assert.Contains("failed", locked.Headers.Location?.OriginalString);
    }

    private static async Task<string> GetAccessTokenAsync(HttpClient client)
    {
        const string callback = "https://localhost:7062/swagger/oauth2-redirect.html";
        // PKCE sends the challenge first and proves possession of the verifier during exchange.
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
            // A submitted role must never override the role assigned by Identity.
            ["role"] = "Admin"
        });
        return await client.PostAsync("/account/sign-in", form);
    }
}
