using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using MovieApi.Controllers;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Checks logging thresholds and HTTP results for the movie list.
/// </summary>
public class MovieReadLoggingTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("?pageSize=200", 200, 100, LogLevel.Debug)]
    [InlineData("", 10, 10, LogLevel.Debug)]
    [InlineData("?pageSize=200", 200, 100, LogLevel.Information)]
    public async Task PaginationReportsRequestedAndEffectiveSizes(
        string query, int requested, int effective, LogLevel minimum)
    {
        using var logs = new CatalogLogs();
        using var host = logs.Attach(factory, minimum);
        await using var database = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(host, database);
        using var client = MovieApiTestHost.CreateClient(app);

        using var response = await client.GetAsync(MovieApiTestHost.MoviesRoute + query);

        response.EnsureSuccessStatusCode();
        Assert.Equal("[]", await response.Content.ReadAsStringAsync());
        using var header = JsonDocument.Parse(Assert.Single(response.Headers.GetValues("X-Pagination")));
        Assert.Equal(effective, header.RootElement.GetProperty("pageSize").GetInt32());
        var events = logs.For<MoviesController>(LogLevel.Debug);
        if (minimum == LogLevel.Information)
        {
            Assert.Empty(events);
            return;
        }

        var entry = Assert.Single(events);
        Assert.Equal(requested, entry.Properties["RequestedPageSize"]);
        Assert.Equal(effective, entry.Properties["EffectivePageSize"]);
    }
}
