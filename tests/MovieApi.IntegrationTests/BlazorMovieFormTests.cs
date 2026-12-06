using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

public partial class BlazorMovieFormTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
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

    private static HttpClient CreateBrowserClient(WebApplicationFactory<Program> app, bool? isEditor)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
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
        var token = AntiforgeryField().Match(html);
        Assert.True(token.Success, "The rendered form should contain an antiforgery field.");
        var cookies = client.DefaultRequestHeaders.GetValues("Cookie").ToList();
        cookies.AddRange(response.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies));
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
