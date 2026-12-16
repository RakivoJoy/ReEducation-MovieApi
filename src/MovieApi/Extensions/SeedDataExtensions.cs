using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Builder;
using MovieApi.Data;

namespace MovieApi.Extensions;

/// <summary>
/// Runs optional development database initialization before the host accepts requests.
/// </summary>
public static partial class SeedDataExtensions
{
    [LoggerMessage(1, LogLevel.Critical, "Development database initialization aborted startup ({ExceptionType})")]
    private static partial void LogInitializationFailure(ILogger logger, string exceptionType);

    /// <summary>Applies migrations and adds demo movies when development seeding is enabled.</summary>
    /// <param name="app">The application whose configuration and services control seeding.</param>
    /// <remarks>The catalog is seeded only when it contains no movies.</remarks>
    public static void SeedData(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("SeedData:Enabled"))
        {
            return;
        }

        try
        {
            using var scope = app.Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<MovieDbContext>();
            MovieDatabaseInitializer.Initialize(database);
        }
        catch (Exception exception)
        {
            // Keep database details out of the event and preserve the original startup failure.
            LogInitializationFailure(app.Logger, exception.GetType().Name);
            throw;
        }
    }
}
