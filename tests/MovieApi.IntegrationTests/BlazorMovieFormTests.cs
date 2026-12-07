using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Exercises Blazor movie forms and browser editor sessions through HTTP.
/// </summary>
public partial class BlazorMovieFormTests(WebApplicationFactory<Program> factory)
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
    [InlineData("valid", "New film", HttpStatusCode.Redirect)]
    [InlineData("valid", "", HttpStatusCode.OK)]
    [InlineData(null, "New film", HttpStatusCode.BadRequest)]
    [InlineData("invalid", "New film", HttpStatusCode.BadRequest)]
    public async Task CreateFormRequiresValidValuesAndAntiforgery(
        string? submittedToken, string title, HttpStatusCode expectedStatus)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: true);
        var token = await GetFormTokenAsync(client, "/movies/create");
        using var form = MovieForm("create-movie", title, submittedToken == "valid" ? token : submittedToken);

        // Act
        using var response = await client.PostAsync("/movies/create", form);
        await using var database = testDatabase.CreateContext();
        var saved = await database.Movies.SingleOrDefaultAsync();

        // Assert
        Assert.Equal(expectedStatus, response.StatusCode);
        if (expectedStatus == HttpStatusCode.Redirect)
        {
            Assert.NotNull(saved);
            Assert.Equal(title, saved.Title);
            Assert.Equal($"/movies/{saved.Id}", response.Headers.Location?.AbsolutePath);
        }
        else
        {
            Assert.Null(saved);
        }
    }

    [Theory]
    [InlineData("valid", null)]
    [InlineData("blank", "enter a role")]
    [InlineData("duplicate", "only once")]
    [InlineData("missing", "no longer exist")]
    [InlineData("malformed", "Check the submitted cast")]
    [InlineData("documentary", "at most 10")]
    public async Task CreateFormSavesMovieAndCastTogether(string scenario, string? error)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: true);
        await using var database = testDatabase.CreateContext();
        var actors = Enumerable.Range(1, 11)
            .Select(index => new Actor { Name = $"Actor {index}", BirthYear = 1980 })
            .ToArray();
        database.Actors.AddRange(actors);
        await database.SaveChangesAsync();

        const string path = "/movies/create";
        var token = await GetFormTokenAsync(client, path);
        using var movieForm = MovieForm("create-movie", "Cast premiere", token,
            genres: [scenario == "documentary" ? "Documentary" : "Drama"]);
        var fields = System.Web.HttpUtility.ParseQueryString(await movieForm.ReadAsStringAsync());
        var count = scenario == "documentary" ? 11 : 2;
        for (var index = 0; index < count; index++)
        {
            var actorId = scenario switch
            {
                "duplicate" => actors[0].Id,
                "missing" => int.MaxValue - index,
                _ => actors[index].Id
            };
            fields[$"Cast[{index}].ActorId"] = scenario == "malformed" ? "invalid" :
                actorId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            fields[$"Cast[{index}].Role"] = scenario == "blank" ? "" : $"Role {index}";
        }

        using var form = new FormUrlEncodedContent(fields.AllKeys.Select(key => KeyValuePair.Create(key!, fields[key]!)));
        using var response = await client.PostAsync(path, form);

        if (error is not null)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(error, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
            Assert.Empty(await database.Movies.ToListAsync());
            Assert.Empty(await database.MovieActors.ToListAsync());
            return;
        }

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var movie = await database.Movies.Include(movie => movie.Cast).SingleAsync();
        Assert.Equal($"/movies/{movie.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Collection(movie.Cast.OrderBy(member => member.Role),
            member => Assert.Equal("Role 0", member.Role),
            member => Assert.Equal("Role 1", member.Role));
        var details = await client.GetStringAsync($"/movies/{movie.Id}");
        Assert.Contains("Actor 1 as Role 0", details, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("editor", HttpStatusCode.OK)]
    [InlineData("no-token", HttpStatusCode.BadRequest)]
    [InlineData("blank-name", HttpStatusCode.BadRequest)]
    [InlineData("invalid-year", HttpStatusCode.BadRequest)]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("viewer", HttpStatusCode.Forbidden)]
    public async Task CreateCastActorRequiresValidDetailsAndAnEditorSession(
        string scenario, HttpStatusCode expectedStatus)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: scenario switch
        {
            "anonymous" => null,
            "viewer" => false,
            _ => true
        });
        var fields = new Dictionary<string, string>
        {
            ["Name"] = scenario == "blank-name" ? " " : "Actor from cast editor",
            ["BirthYear"] = scenario == "invalid-year" ? "2101" : "1982"
        };
        if (scenario is not ("anonymous" or "viewer" or "no-token"))
        {
            fields["__RequestVerificationToken"] = await GetFormTokenAsync(client, "/movies/create");
        }

        using var form = new FormUrlEncodedContent(fields);
        using var response = await client.PostAsync("/movies/cast/actors", form);

        Assert.Equal(expectedStatus, response.StatusCode);
        await using var database = testDatabase.CreateContext();
        if (expectedStatus == HttpStatusCode.OK)
        {
            var actor = await database.Actors.SingleAsync();
            Assert.Equal(actor.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                await response.Content.ReadAsStringAsync());
            Assert.Equal("Actor from cast editor", actor.Name);
            Assert.Equal(1982, actor.BirthYear);
        }
        else
        {
            Assert.Empty(await database.Actors.ToListAsync());
        }
    }

    [Theory]
    [InlineData("replace", HttpStatusCode.Redirect)]
    [InlineData("clear", HttpStatusCode.Redirect)]
    [InlineData("invalid", HttpStatusCode.OK)]
    [InlineData("malformed", HttpStatusCode.OK)]
    [InlineData("stale", HttpStatusCode.Conflict)]
    public async Task EditCastAppliesOnlyValidCurrentSubmissions(string scenario, HttpStatusCode expectedStatus)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: true);
        await using var database = testDatabase.CreateContext();
        var original = new Actor { Name = "Original actor", BirthYear = 1980 };
        var removed = new Actor { Name = "Departing actor", BirthYear = 1981 };
        var added = new Actor { Name = "New actor", BirthYear = 1982 };
        var movie = new Movie { Title = "Cast changes", Year = 2024, Duration = 90 };
        movie.Cast.Add(new MovieActor { Actor = original, Role = "Original role" });
        movie.Cast.Add(new MovieActor { Actor = removed, Role = null });
        database.AddRange(movie, added);
        await database.SaveChangesAsync();

        var path = $"/movies/{movie.Id}/cast/edit";
        var details = await client.GetStringAsync($"/movies/{movie.Id}");
        Assert.Contains($"href=\"{path}\">Edit cast", details, StringComparison.Ordinal);
        var html = await client.GetStringAsync(path);
        Assert.Contains("Original role", html, StringComparison.Ordinal);
        Assert.Contains("Departing actor", html, StringComparison.Ordinal);
        var token = await GetFormTokenAsync(client, path);
        var fields = new Dictionary<string, string>
        {
            ["_handler"] = "edit-cast",
            ["Version"] = movie.CatalogVersion.ToString(),
            ["__RequestVerificationToken"] = token
        };
        if (scenario != "clear")
        {
            fields["Cast[0].ActorId"] = scenario == "malformed" ? "invalid" :
                original.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            fields["Cast[0].Role"] = scenario == "invalid" ? "" : "Updated role";
            fields["Cast[1].ActorId"] = added.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            fields["Cast[1].Role"] = "New role";
        }

        if (scenario == "stale")
        {
            using var assignment = await client.PostAsJsonAsync($"/api/movies/{movie.Id}/actors/{removed.Id}",
                new { Role = "Concurrent role" });
            Assert.Equal(HttpStatusCode.NoContent, assignment.StatusCode);
        }

        using var form = new FormUrlEncodedContent(fields);
        using var response = await client.PostAsync(path, form);
        await using var verification = testDatabase.CreateContext();
        var cast = await verification.MovieActors.Where(member => member.MovieId == movie.Id)
            .ToDictionaryAsync(member => member.ActorId, member => member.Role);

        Assert.Equal(expectedStatus, response.StatusCode);
        switch (scenario)
        {
            case "replace":
                Assert.Equal(2, cast.Count);
                Assert.Equal("Updated role", cast[original.Id]);
                Assert.Equal("New role", cast[added.Id]);
                break;
            case "clear":
                Assert.Empty(cast);
                break;
            case "stale":
                Assert.Equal(2, cast.Count);
                Assert.Equal("Original role", cast[original.Id]);
                Assert.Equal("Concurrent role", cast[removed.Id]);
                break;
            default:
                Assert.Equal(2, cast.Count);
                Assert.Equal("Original role", cast[original.Id]);
                Assert.Null(cast[removed.Id]);
                break;
        }
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Redirect)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task EditCastRequiresAnEditorSession(bool signedIn, HttpStatusCode expected)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: signedIn ? false : null);

        const string path = "/movies/1/cast/edit";
        using var get = await client.GetAsync(path);
        using var form = new FormUrlEncodedContent([KeyValuePair.Create("_handler", "edit-cast")]);
        using var post = await client.PostAsync(path, form);

        Assert.Equal(expected, get.StatusCode);
        Assert.Equal(expected, post.StatusCode);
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

    [Theory]
    [InlineData(false, HttpStatusCode.Redirect)]
    [InlineData(true, HttpStatusCode.NotFound)]
    public async Task EditFormLoadsCurrentValuesAndHandlesAnUnavailableMovie(
        bool removeBeforePost, HttpStatusCode expectedStatus)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        using var client = CreateBrowserClient(app, isEditor: true);
        var path = $"/movies/{movie.Id}/edit";
        var html = await client.GetStringAsync(path);
        var token = await GetFormTokenAsync(client, path);
        using var form = MovieForm("edit-movie", "Updated film", token);
        await using var database = testDatabase.CreateContext();
        if (removeBeforePost)
        {
            await database.Movies.ExecuteDeleteAsync();
        }

        // Act
        using var response = await client.PostAsync(path, form);
        var saved = await database.Movies.SingleOrDefaultAsync();

        // Assert
        Assert.Contains("name=\"Input.Title\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"Arrival\"", html, StringComparison.Ordinal);
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(removeBeforePost ? null : "Updated film", saved?.Title);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.Redirect)]
    [InlineData(false, HttpStatusCode.BadRequest)]
    public async Task DeleteFormOnlyDeletesAfterAConfirmedPost(bool includeToken, HttpStatusCode expectedStatus)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        using var client = CreateBrowserClient(app, isEditor: true);
        var path = $"/movies/{movie.Id}/delete";
        var html = await client.GetStringAsync(path);
        var token = await GetFormTokenAsync(client, path);
        await using var database = testDatabase.CreateContext();
        var remainedAfterGet = await database.Movies.AnyAsync();
        var fields = new Dictionary<string, string> { ["_handler"] = "delete-movie" };
        if (includeToken)
        {
            fields["__RequestVerificationToken"] = token;
        }

        using var form = new FormUrlEncodedContent(fields);

        // Act
        using var response = await client.PostAsync(path, form);
        var remainedAfterPost = await database.Movies.AnyAsync();

        // Assert
        Assert.True(remainedAfterGet);
        Assert.Contains("<strong>Arrival</strong>", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/movies\">Cancel", html, StringComparison.Ordinal);
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(!includeToken, remainedAfterPost);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EditorFormsRetainValuesAndShowErrorsByField(bool editing)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        var movie = editing ? await AddMovieWithRelationsAsync(app) : null;
        using var client = CreateBrowserClient(app, isEditor: true);
        var path = editing ? $"/movies/{movie!.Id}/edit" : "/movies/create";
        var token = await GetFormTokenAsync(client, path);
        var title = new string('A', 201);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["_handler"] = editing ? "edit-movie" : "create-movie",
            ["Input.Title"] = title,
            ["Input.Year"] = "1700",
            ["Input.Duration"] = "0",
            ["__RequestVerificationToken"] = token
        });

        // Act
        using var response = await client.PostAsync(path, form);
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"value=\"{title}\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"1700\"", html, StringComparison.Ordinal);
        foreach (var field in new[] { "title", "genres", "year", "duration" })
        {
            Assert.Contains($"id=\"{field}-error\"><div class=\"validation-message\"", html, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("PG-13", "PG-13")]
    [InlineData("", null)]
    public async Task CreateFormPersistsTheSelectedContentRating(string selection, string? expectedRating)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: true);
        var token = await GetFormTokenAsync(client, "/movies/create");
        using var form = MovieForm("create-movie", "Rated movie", token, selection);

        // Act
        using var response = await client.PostAsync("/movies/create", form);
        await using var database = testDatabase.CreateContext();
        var saved = await database.Movies.SingleAsync();
        var details = await client.GetStringAsync($"/movies/{saved.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expectedRating, saved.ContentRating);
        Assert.Contains($"Content rating: {expectedRating ?? "Unrated"}", details, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("PG-13", "PG-13")]
    [InlineData("", null)]
    public async Task EditFormPreselectsAndReplacesOrClearsContentRating(string selection, string? expectedRating)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        var movie = await AddMovieWithRelationsAsync(app);
        await using var database = testDatabase.CreateContext();
        await database.Movies.ExecuteUpdateAsync(items => items.SetProperty(item => item.ContentRating, "PG"));
        using var client = CreateBrowserClient(app, isEditor: true);
        var path = $"/movies/{movie.Id}/edit";
        var initial = await client.GetStringAsync(path);
        var token = await GetFormTokenAsync(client, path);
        using var form = MovieForm("edit-movie", movie.Title, token, selection);

        // Act
        using var response = await client.PostAsync(path, form);
        var saved = await database.Movies.SingleAsync();

        // Assert
        Assert.Contains("<option value=\"PG\" selected", initial, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(expectedRating, saved.ContentRating);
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EditorFormsSaveMultipleGenresAndShowTheirSelection(bool editing)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: true);
        var movie = editing ? await AddMovieWithRelationsAsync(app, budget: 1_000_000m) : null;
        var path = editing ? $"/movies/{movie!.Id}/edit" : "/movies/create";
        var token = await GetFormTokenAsync(client, path);
        using var form = MovieForm(editing ? "edit-movie" : "create-movie", "Two genres", token,
            genres: ["Documentary", "Drama"]);

        using var response = await client.PostAsync(path, form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var database = testDatabase.CreateContext();
        var saved = await database.Movies.Include(item => item.Genres).SingleAsync();
        string[] expected = ["Documentary", "Drama"];
        Assert.Equal(expected, saved.Genres.Select(genre => genre.Name).Order());
        var editForm = await client.GetStringAsync($"/movies/{saved.Id}/edit");
        Assert.Contains("value=\"Documentary\" selected", editForm, StringComparison.Ordinal);
        Assert.Contains("value=\"Drama\" selected", editForm, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EditorFormsReportUnknownGenresOnTheField(bool editing)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateBrowserClient(app, isEditor: true);
        var movie = editing ? await AddMovieWithRelationsAsync(app) : null;
        var path = editing ? $"/movies/{movie!.Id}/edit" : "/movies/create";
        var token = await GetFormTokenAsync(client, path);
        using var form = MovieForm(editing ? "edit-movie" : "create-movie", "Uncommitted title", token,
            genres: ["Drama", "Unknown genre"]);

        using var response = await client.PostAsync(path, form);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"genres-error\"><div class=\"validation-message\"", html, StringComparison.Ordinal);
        Assert.Contains("Select an existing genre.", html, StringComparison.Ordinal);
        await using var database = testDatabase.CreateContext();
        var saved = await database.Movies.Include(item => item.Genres).SingleOrDefaultAsync();
        Assert.Equal(movie?.Title, saved?.Title);
        if (saved is not null)
        {
            Assert.Equal("Science fiction", Assert.Single(saved.Genres).Name);
        }
    }

    private static HttpClient CreateBrowserClient(
        WebApplicationFactory<Program> app, bool? isEditor, bool handleCookies = false)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = handleCookies
        });

        if (isEditor.HasValue)
        {
            var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
            var options = app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
            var claims = new List<Claim> { new("name", "Test User"), new("sub", "catalog-test-user") };
            if (isEditor.Value)
            {
                claims.Add(new Claim("roles", "Catalog.Editor"));
            }

            var identity = new ClaimsIdentity(claims, scheme, "name", "roles");
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), scheme);
            client.DefaultRequestHeaders.Add("Cookie", $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}");
        }

        return client;
    }

    private static async Task<string> GetFormTokenAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var token = ReadAntiforgeryToken(html);
        var cookies = client.DefaultRequestHeaders.GetValues("Cookie").ToList();
        cookies.AddRange(response.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies));
        return token;
    }

    private static async Task<HttpResponseMessage> SignInAsLocalEditorAsync(HttpClient client)
    {
        var catalog = await client.GetStringAsync("/movies");
        Assert.Contains("Sign in as local editor", catalog, StringComparison.Ordinal);
        using var form = AntiforgeryForm(catalog);
        return await client.PostAsync("/account/sign-in", form);
    }

    private static FormUrlEncodedContent AntiforgeryForm(string html) =>
        new([KeyValuePair.Create("__RequestVerificationToken", ReadAntiforgeryToken(html))]);

    private static string ReadAntiforgeryToken(string html)
    {
        var token = AntiforgeryField().Match(html);
        Assert.True(token.Success, "The rendered form should contain an antiforgery field.");
        return WebUtility.HtmlDecode(token.Groups[1].Value);
    }

    private static FormUrlEncodedContent MovieForm(string handler, string title, string? token,
        string? rating = null, string[]? genres = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["_handler"] = handler,
            ["Input.Title"] = title,
            ["Input.Year"] = "2024",
            ["Input.Duration"] = "110"
        };
        if (token is not null)
        {
            fields["__RequestVerificationToken"] = token;
        }

        if (rating is not null)
        {
            fields["Input.ContentRating"] = rating;
        }

        return new FormUrlEncodedContent(fields.Concat((genres ?? ["Drama"])
            .Select(name => KeyValuePair.Create("Input.Genres", name))));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryField();
}
