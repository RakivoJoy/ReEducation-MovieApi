using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.Models;
using Xunit;
using static MovieApi.IntegrationTests.BlazorFormTestClient;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies cast changes submitted through Blazor forms.
/// </summary>
public class BlazorCastFormTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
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
    [InlineData("keep-unassigned", HttpStatusCode.Redirect)]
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
        var unassigned = new Actor { Name = "Departing actor", BirthYear = 1981 };
        var added = new Actor { Name = "New actor", BirthYear = 1982 };
        var movie = new Movie { Title = "Cast changes", Year = 2024, Duration = 90 };
        movie.Cast.Add(new MovieActor { Actor = original, Role = "Original role" });
        movie.Cast.Add(new MovieActor { Actor = unassigned, Role = null });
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
            var keepUnassigned = scenario == "keep-unassigned";
            var secondActor = keepUnassigned ? unassigned : added;
            fields["Cast[1].ActorId"] = secondActor.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            fields["Cast[1].Role"] = keepUnassigned ? "" : "New role";
        }

        if (scenario == "stale")
        {
            using var editor = await CreateAdminApiClientAsync(app);
            using var assignment = await editor.PostAsJsonAsync($"/api/movies/{movie.Id}/actors/{unassigned.Id}",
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
            case "keep-unassigned":
                Assert.Equal(2, cast.Count);
                Assert.Equal("Updated role", cast[original.Id]);
                Assert.Null(cast[unassigned.Id]);
                break;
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
                Assert.Equal("Concurrent role", cast[unassigned.Id]);
                break;
            default:
                Assert.Equal(2, cast.Count);
                Assert.Equal("Original role", cast[original.Id]);
                Assert.Null(cast[unassigned.Id]);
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
}
