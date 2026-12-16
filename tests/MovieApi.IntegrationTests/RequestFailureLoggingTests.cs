using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MovieApi.Service.Contracts;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies the Development host's existing diagnostics for failed and unmatched requests.
/// </summary>
public class RequestFailureLoggingTests
{
    [Fact]
    public async Task FailedServiceResolutionProducesOneErrorWithTheOriginalException()
    {
        using var logs = new CatalogLogs();
        using var factory = new WebApplicationFactory<Program>();
        var failure = new InvalidOperationException("Simulated catalog failure");
        using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .UseSetting("SeedData:Enabled", "false")
            .ConfigureLogging(logging => logging.AddProvider(logs))
            .ConfigureTestServices(services => services.AddScoped<IMovieService>(_ => throw failure)));
        using var client = MovieApiTestHost.CreateClient(app);

        using var response = await client.GetAsync(MovieApiTestHost.MoviesRoute);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var error = Assert.Single(logs.At(LogLevel.Error));
        Assert.Equal("Microsoft.AspNetCore.Diagnostics.DeveloperExceptionPageMiddleware", error.Category);
        Assert.Same(failure, error.Exception);
    }

    [Fact]
    public async Task UnmatchedRouteProducesNoError()
    {
        using var logs = new CatalogLogs();
        using var factory = new WebApplicationFactory<Program>();
        using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .UseSetting("SeedData:Enabled", "false")
            .ConfigureLogging(logging => logging.AddProvider(logs)));
        using var client = MovieApiTestHost.CreateClient(app);

        using var response = await client.GetAsync("/api/unmatched-route");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(logs.At(LogLevel.Error));
    }
}
