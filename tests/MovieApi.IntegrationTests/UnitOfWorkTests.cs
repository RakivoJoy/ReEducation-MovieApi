using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Controllers;
using MovieApi.Models;
using MovieApi.Repositories;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

public sealed class UnitOfWorkTests(WebApplicationFactory<WeatherForecastController> factory)
    : IClassFixture<WebApplicationFactory<WeatherForecastController>>
{
    [Fact]
    public async Task CompleteSavesChangesStagedByRepositoriesInTheSameScope()
    {
        await using var database = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, database);
        await using var writer = app.Services.CreateAsyncScope();
        await using var reader = app.Services.CreateAsyncScope();
        var work = writer.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var otherWork = reader.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var movie = new Movie { Title = "Arrival", Year = 2016, Genre = "Science fiction", Duration = 116 };
        var actor = new Actor { Name = "Amy Adams", BirthYear = 1974 };

        writer.ServiceProvider.GetRequiredService<IMovieRepository>().Add(movie);
        work.Actors.Add(actor);

        Assert.Same(work.Movies, writer.ServiceProvider.GetRequiredService<IMovieRepository>());
        Assert.NotSame(work.Movies, otherWork.Movies);
        Assert.Empty(await otherWork.Movies.ListAsync(null, null, null, CancellationToken.None));
        Assert.Empty(await otherWork.Actors.ListAsync(CancellationToken.None));

        await work.CompleteAsync(CancellationToken.None);

        Assert.Equal(movie.Title, (await otherWork.Movies.FindSummaryAsync(movie.Id, CancellationToken.None))?.Title);
        Assert.Equal(actor.Name, (await otherWork.Actors.FindAsync(actor.Id, CancellationToken.None))?.Name);
    }
}
