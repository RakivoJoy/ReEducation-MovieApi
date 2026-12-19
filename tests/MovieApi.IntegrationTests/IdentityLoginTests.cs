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

        Assert.True((await users.RemoveFromRoleAsync(user, role)).Succeeded);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path + "/edit")).StatusCode);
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
