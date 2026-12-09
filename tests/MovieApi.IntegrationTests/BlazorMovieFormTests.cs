using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static MovieApi.IntegrationTests.BlazorFormTestClient;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies movie creation, editing, and deletion through Blazor forms.
/// </summary>
public class BlazorMovieFormTests(WebApplicationFactory<Program> factory)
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
}
