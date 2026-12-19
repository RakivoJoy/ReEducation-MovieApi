using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Data;
using MovieApi.Models;

namespace MovieApi.IntegrationTests;

/// <summary>Starts disposable catalog test hosts and builds common test data.</summary>
internal static class MovieApiTestHost
{
    internal const string MoviesRoute = "/api/movies";

    /// <summary>
    /// Runs a competing action after the request reaches its save and before EF Core issues writes.
    /// </summary>
    /// <remarks>
    /// Run competing writes through a separate context or a host without this interceptor. This avoids
    /// re-entering the callback and lets the original write exercise the real SQL Server constraints.
    /// </remarks>
    internal sealed class BeforeSave(Func<CancellationToken, Task> concurrentWrite) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await concurrentWrite(cancellationToken);
            return result;
        }
    }

    internal static async Task<WebApplicationFactory<Program>> CreateAppAsync(
        WebApplicationFactory<Program> factory,
        SqlServerTestDatabase testDatabase, SaveChangesInterceptor? interceptor = null)
    {
        var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:MovieApi", testDatabase.ConnectionString);
            if (interceptor is not null)
            {
                builder.ConfigureTestServices(services =>
                    services.ConfigureDbContext<MovieDbContext>(options => options.AddInterceptors(interceptor)));
            }
        });

        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<MovieDbContext>().Database.MigrateAsync();
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    internal static HttpClient CreateClient(WebApplicationFactory<Program> app, bool allowAutoRedirect = true) =>
        app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = allowAutoRedirect
        });

    internal static async Task<HttpClient> CreateAdminApiClientAsync(WebApplicationFactory<Program> app)
    {
        // Use the same signed cookie and request token as Swagger. Login tests exercise real passwords.
        var client = BlazorFormTestClient.CreateBrowserClient(app, isEditor: true);
        using var response = await client.GetAsync("/api/antiforgery");
        response.EnsureSuccessStatusCode();
        var session = System.Linq.Enumerable.Single(client.DefaultRequestHeaders.GetValues("Cookie"));
        var antiforgery = System.Linq.Enumerable.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0];
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", $"{session}; {antiforgery}");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await response.Content.ReadAsStringAsync());
        return client;
    }

    internal static Task<Genre> FindGenreAsync(MovieDbContext database, string name = "Drama") =>
        database.Genres.SingleAsync(genre => genre.Name == name);

    internal static async Task<Movie> AddMovieWithRelationsAsync(
        WebApplicationFactory<Program> app, decimal budget = 47_000_000m, string title = "Arrival")
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
        var movie = new Movie
        {
            Title = title,
            Year = 2016,
            Genres = { await FindGenreAsync(database, "Science fiction") },
            Duration = 116,
            Details = new MovieDetails { Synopsis = "A linguist makes first contact.", Language = "English", Budget = budget },
            Reviews = { new Review { ReviewerName = "Alex", Comment = "Thoughtful", Rating = 5 } },
            Actors = { new Actor { Name = "Amy Adams", BirthYear = 1974 } }
        };
        database.Movies.Add(movie);
        await database.SaveChangesAsync();
        return movie;
    }
}
