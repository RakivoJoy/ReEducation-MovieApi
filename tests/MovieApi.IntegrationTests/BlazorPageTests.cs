using System.Data.Common;
using System.Threading;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.QuickGrid;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MovieApi.Components;
using MovieApi.Data;
using MovieApi.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies catalog pages rendered by the Blazor host.</summary>
public class BlazorPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task MoviesRouteRendersRazorPageAsHtml()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);

        // Act
        using var response = await client.GetAsync("/movies");
        var html = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<h1>Movie catalog</h1>", html, StringComparison.Ordinal);
        Assert.Contains("The movie catalog is empty.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MoviesRouteRendersCatalogFields()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var html = await client.GetStringAsync("/movies");

        // Assert
        Assert.Contains($"href=\"/movies/{movie.Id}\">{movie.Title}", html, StringComparison.Ordinal);
        Assert.Contains(Assert.Single(movie.Genres).Name, html, StringComparison.Ordinal);
        Assert.Contains(">2016</td>", html, StringComparison.Ordinal);
        Assert.Contains(">116</td>", html, StringComparison.Ordinal);
        Assert.Contains(">Unrated</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CatalogAndDetailsShowAStoredContentRating()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        await using var database = testDatabase.CreateContext();
        var movie = new Models.Movie
        {
            Title = "Rated film", Genres = { await MovieApiTestHost.FindGenreAsync(database) }, Year = 2024, Duration = 100, ContentRating = "PG-13"
        };
        database.Movies.Add(movie);
        await database.SaveChangesAsync();

        // Act
        var list = await client.GetStringAsync("/movies");
        var details = await client.GetStringAsync($"/movies/{movie.Id}");

        // Assert
        Assert.Contains(">PG-13</td>", list, StringComparison.Ordinal);
        Assert.Contains("Content rating: PG-13", details, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DetailRouteShowsRelatedDataAndReturnsNotFoundForMissingMovie()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        var movie = await AddMovieWithRelationsAsync(app);

        // Act
        var html = await client.GetStringAsync($"/movies/{movie.Id}");
        using var missing = await client.GetAsync("/movies/0");

        // Assert
        Assert.Contains($"<h1>{movie.Title}</h1>", html, StringComparison.Ordinal);
        Assert.Contains("A linguist makes first contact.", html, StringComparison.Ordinal);
        Assert.Contains("Amy Adams", html, StringComparison.Ordinal);
        Assert.Contains("Thoughtful", html, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task DevelopmentRootStillOpensSwagger()
    {
        // Arrange
        using var client = CreateClient(factory);

        // Act
        using var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/swagger/index.html", response.RequestMessage?.RequestUri?.AbsolutePath);
    }

    [Fact]
    public async Task CatalogStartsWithTenFilteredResults()
    {
        // Arrange. Use padded titles so alphabetical order matches the numeric suffix.
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        await using var database = testDatabase.CreateContext();
        var drama = await MovieApiTestHost.FindGenreAsync(database);
        database.Movies.AddRange(Enumerable.Range(1, 12).Select(index => new Models.Movie
        {
            Title = $"Practice {index:00}", Genres = { drama }, Year = 2024, Duration = 100
        }));
        await AddMovieWithRelationsAsync(app);
        await database.SaveChangesAsync();

        // Act
        var html = await client.GetStringAsync("/movies?q=Practice");

        // Assert
        Assert.Contains(">Practice 01</a>", html, StringComparison.Ordinal);
        Assert.Contains(">Practice 10</a>", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Practice 11</a>", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Arrival</a>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CatalogOrdersMatchingTitlesBeforeApplyingThePageBoundary()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        await using var database = testDatabase.CreateContext();
        var drama = await MovieApiTestHost.FindGenreAsync(database);
        var movies = Enumerable.Range(1, 12).Select(index => new Models.Movie
        {
            Title = $"Practice {13 - index:D2}",
            Genres = { drama }, Year = 2024, Duration = 100
        }).ToArray();
        var excluded = new Models.Movie { Title = "Other film", Genres = { await MovieApiTestHost.FindGenreAsync(database) }, Year = 2024, Duration = 100 };
        database.Movies.AddRange(movies);
        database.Movies.Add(excluded);
        await database.SaveChangesAsync();

        var html = await client.GetStringAsync("/movies?q=Practice");

        var byTitle = movies.OrderBy(movie => movie.Title, StringComparer.Ordinal).ToArray();
        var previousIndex = -1;
        foreach (var movie in byTitle.Take(10))
        {
            var index = html.IndexOf($"href=\"/movies/{movie.Id}\"", StringComparison.Ordinal);
            Assert.True(index > previousIndex, $"Movie {movie.Id} should appear in title order.");
            previousIndex = index;
        }

        foreach (var movie in byTitle.Skip(10).Append(excluded))
        {
            Assert.DoesNotContain($"href=\"/movies/{movie.Id}\"", html, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("riva", true, false)]
    [InlineData("  ", true, true)]
    [InlineData("missing title", false, false)]
    public async Task CatalogSearchMatchesPartialTitlesAndTrimsWhitespace(
        string query, bool showsArrival, bool showsOtherMovie)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);
        await AddMovieWithRelationsAsync(app);
        await using var database = testDatabase.CreateContext();
        database.Movies.Add(new Models.Movie { Title = "Other film", Genres = { await MovieApiTestHost.FindGenreAsync(database) }, Year = 2024, Duration = 100 });
        await database.SaveChangesAsync();

        // Act
        var html = await client.GetStringAsync($"/movies?q={Uri.EscapeDataString(query)}");

        // Assert
        Assert.Equal(showsArrival, html.Contains(">Arrival</a>", StringComparison.Ordinal));
        Assert.Equal(showsOtherMovie, html.Contains(">Other film</a>", StringComparison.Ordinal));
        Assert.Equal(!showsArrival, html.Contains("No movies match your search.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SupersededLoadDoesNotPropagateSqlException()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var app = await MovieApiTestHost.CreateAppAsync(factory, testDatabase);
        await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        var interceptor = new FailFirstQueryAfterCancellation();
        await using var gridApp = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.ConfigureDbContext<MovieDbContext>(options => options.AddInterceptors(interceptor));
            services.AddScoped<NavigationManager, CatalogNavigationManager>();
        }));
        await using var scope = gridApp.Services.CreateAsyncScope();
        await using var renderer = new CatalogRenderer(scope.ServiceProvider);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        // Act. The refresh cancels the first query while it is still pending.
        var initialRender = renderer.Dispatcher.InvokeAsync(renderer.RenderCatalogAsync);
        if (await Task.WhenAny(initialRender, interceptor.QueryStarted.Task).WaitAsync(timeout.Token) == initialRender)
        {
            await initialRender;
        }
        await interceptor.QueryStarted.Task.WaitAsync(timeout.Token);
        var grid = await renderer.Dispatcher.InvokeAsync(renderer.GetGrid);
        await renderer.Dispatcher.InvokeAsync(grid.RefreshDataAsync).WaitAsync(timeout.Token);
        await initialRender.WaitAsync(timeout.Token);

        // Assert. The replacement load succeeded and the original render observed no exception.
        Assert.Equal(1, grid.Pagination?.TotalItemCount);
    }

    /// <summary>Lets a replacement load cancel the first query before SQL Server reports a failure.</summary>
    private sealed class FailFirstQueryAfterCancellation : DbCommandInterceptor
    {
        private int queryCount;
        public TaskCompletionSource QueryStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref queryCount) == 1)
            {
                var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                using var registration = cancellationToken.Register(() => canceled.TrySetResult());
                QueryStarted.SetResult();
                await canceled.Task.WaitAsync(TimeSpan.FromSeconds(15), CancellationToken.None);

                // Force the exception type SqlClient can report for a canceled operation without racing its wire protocol.
                command.CommandText = "THROW 50000, 'Simulated failure from a superseded catalog query.', 1;";
                await using var reader = await command.ExecuteReaderAsync(CancellationToken.None);
            }

            return result;
        }
    }

    /// <summary>Supplies a catalog URL to the grid during in-process rendering.</summary>
    private sealed class CatalogNavigationManager : NavigationManager
    {
        public CatalogNavigationManager() => Initialize("https://localhost/", "https://localhost/movies");
    }

#pragma warning disable BL0006 // Inspect rendered components through the Blazor renderer test harness.
    /// <summary>Renders the catalog and exposes its QuickGrid for a second load.</summary>
    private sealed class CatalogRenderer(IServiceProvider services)
        : Renderer(services, services.GetRequiredService<ILoggerFactory>())
    {
        private int catalogId;
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

        public Task RenderCatalogAsync()
        {
            catalogId = AssignRootComponentId(InstantiateComponent(typeof(CatalogGrid)));
            return RenderRootComponentAsync(catalogId, ParameterView.Empty);
        }

        public QuickGrid<Movie> GetGrid() => (QuickGrid<Movie>)GetGridFrame().Component;

        private RenderTreeFrame GetGridFrame()
        {
            var frames = GetCurrentRenderTreeFrames(catalogId);
            for (var index = 0; index < frames.Count; index++)
            {
                var frame = frames.Array[index];
                if (frame.FrameType == RenderTreeFrameType.Component && frame.Component is QuickGrid<Movie>)
                {
                    return frame;
                }
            }

            throw new InvalidOperationException("The catalog did not render a QuickGrid.");
        }

        // A canceled display update skips OnAfterRender, where QuickGrid initializes browser JavaScript.
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) =>
            Task.FromCanceled(new CancellationToken(canceled: true));

        protected override IComponent ResolveComponentForRenderMode(Type componentType, int? parentComponentId,
            IComponentActivator componentActivator, IComponentRenderMode renderMode) =>
            componentActivator.CreateInstance(componentType);

        protected override void HandleException(Exception exception) =>
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(exception);
    }
#pragma warning restore BL0006
}
