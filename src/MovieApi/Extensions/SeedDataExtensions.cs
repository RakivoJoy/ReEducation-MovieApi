using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Builder;
using MovieApi.Data;

namespace MovieApi.Extensions;

public static class SeedDataExtensions
{
    /// <summary>Applies migrations and adds demo movies when development seeding is enabled.</summary>
    /// <param name="app">The application whose configuration and services control seeding.</param>
    /// <remarks>The catalog is seeded only when it contains no movies.</remarks>
    public static void SeedData(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("SeedData:Enabled"))
        {
            return;
        }

        // The startup code needs a scope because the DbContext is a scoped service.
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
        MovieDatabaseInitializer.Initialize(database);
    }
}
