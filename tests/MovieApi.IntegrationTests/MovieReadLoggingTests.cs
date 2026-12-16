using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using MovieApi.Controllers;
using MovieApi.Data;
using MovieApi.DTOs;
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

    [Theory]
    [InlineData("?genre=Science%20fiction&actor=Amy%20Adams&year=2016", true, true, true, LogLevel.Trace)]
    [InlineData("?year=2016", false, true, false, LogLevel.Trace)]
    [InlineData("?genre=Science%20fiction", true, false, false, LogLevel.Trace)]
    [InlineData("?genre=%20%20", false, false, false, LogLevel.Trace)]
    [InlineData("", false, false, false, LogLevel.Debug)]
    public async Task FilterTraceDescribesPredicatesWithoutSearchText(
        string query, bool genre, bool year, bool actor, LogLevel minimum)
    {
        using var logs = new CatalogLogs();
        using var host = logs.Attach(factory, minimum);
        await using var database = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(host, database);
        using var client = MovieApiTestHost.CreateClient(app);
        await MovieApiTestHost.AddMovieWithRelationsAsync(app);

        var movies = await client.GetFromJsonAsync<MovieDto[]>(MovieApiTestHost.MoviesRoute + query);

        Assert.Equal("Arrival", Assert.Single(movies!).Title);
        Assert.Single(logs.For<MoviesController>(LogLevel.Debug));
        var events = logs.For<MovieRepository>(LogLevel.Trace);
        if (minimum == LogLevel.Debug)
        {
            Assert.Empty(events);
            return;
        }

        var entry = Assert.Single(events);
        Assert.Equal(genre, entry.Properties["GenreApplied"]);
        Assert.Equal(year, entry.Properties["YearApplied"]);
        Assert.Equal(actor, entry.Properties["ActorApplied"]);
        Assert.DoesNotContain("Science fiction", entry.Message);
        Assert.DoesNotContain("Amy Adams", entry.Message);
        Assert.DoesNotContain("2016", entry.Message);
    }
}
