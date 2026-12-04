using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Controllers;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

public sealed class UnitOfWorkTests(WebApplicationFactory<WeatherForecastController> factory)
    : IClassFixture<WebApplicationFactory<WeatherForecastController>>
{
    [Fact]
    public void ResolvingUnitOfWorkReusesItWithinAScope()
    {
        // Arrange
        var services = factory.Services;
        using var first = services.CreateScope();
        using var second = services.CreateScope();

        // Act
        var work = first.ServiceProvider.GetRequiredService<IUnitOfWork>();

        // Assert
        Assert.Same(work, first.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.NotSame(work, second.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    [Fact]
    public async Task DisposingScopeWithoutCompletingLeavesStagedRowsUnsaved()
    {
        // Arrange
        await using var database = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, database);

        // Act
        await using (var writer = app.Services.CreateAsyncScope())
        {
            var work = writer.ServiceProvider.GetRequiredService<IUnitOfWork>();
            work.Actors.Add(new Actor { Name = "Amy Adams", BirthYear = 1974 });
        }

        // Assert using a fresh scope so the result comes from SQL Server.
        await using var reader = app.Services.CreateAsyncScope();
        var otherWork = reader.ServiceProvider.GetRequiredService<IUnitOfWork>();
        Assert.Empty(await otherWork.Actors.ListAsync(CancellationToken.None));
    }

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

    [Fact]
    public async Task CompletingPersistsAMutationToATrackedMovie()
    {
        // Arrange
        await using var database = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, database);
        var movie = await AddMovieWithRelationsAsync(app);
        await using var writer = app.Services.CreateAsyncScope();
        await using var reader = app.Services.CreateAsyncScope();
        var work = writer.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var otherWork = reader.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var tracked = await work.Movies.FindForUpdateAsync(movie.Id, CancellationToken.None);
        Assert.NotNull(tracked);

        // Act. EF detects the property change on the tracked entity.
        tracked.Title = "Updated title";
        Assert.Equal(movie.Title, (await otherWork.Movies.FindSummaryAsync(movie.Id, CancellationToken.None))?.Title);
        await work.CompleteAsync(CancellationToken.None);

        // Assert
        Assert.Equal("Updated title", (await otherWork.Movies.FindSummaryAsync(movie.Id, CancellationToken.None))?.Title);
    }

    [Fact]
    public async Task ActorUpdateExecutesImmediatelyWhileStagedAddWaitsForCompletion()
    {
        // Arrange
        await using var database = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, database);
        await using var writer = app.Services.CreateAsyncScope();
        await using var reader = app.Services.CreateAsyncScope();
        var work = writer.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var otherWork = reader.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var existing = new Actor { Name = "Amy Adams", BirthYear = 1974 };
        work.Actors.Add(existing);
        await work.CompleteAsync(CancellationToken.None);

        // Act. UpdateAsync uses ExecuteUpdateAsync, while Add stages an insert.
        work.Actors.Add(new Actor { Name = "Jeremy Renner", BirthYear = 1971 });
        var updated = await work.Actors.UpdateAsync(existing.Id,
            new ActorUpdateDto { Name = "Amy Adams (updated)", BirthYear = 1974 }, CancellationToken.None);

        // Assert before calling CompleteAsync again.
        Assert.True(updated);
        var saved = Assert.Single(await otherWork.Actors.ListAsync(CancellationToken.None));
        Assert.Equal("Amy Adams (updated)", saved.Name);
    }

    [Fact]
    public async Task FailedCompletionRollsBackStagedChangesTogether()
    {
        // Arrange. SQL must insert the movie before its dependent review.
        await using var database = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, database);
        await using var writer = app.Services.CreateAsyncScope();
        var work = writer.ServiceProvider.GetRequiredService<IUnitOfWork>();
        work.Movies.Add(new Movie
        {
            Title = "Arrival",
            Year = 2016,
            Genre = "Science fiction",
            Duration = 116,
            Reviews = { new Review { ReviewerName = "Alex", Comment = "Invalid rating", Rating = 0 } }
        });

        // Act. Calling the Unit of Work directly lets us exercise the SQL rating constraint.
        await Assert.ThrowsAsync<DbUpdateException>(() => work.CompleteAsync(CancellationToken.None));

        // Assert using a fresh scope because the failed writer still tracks its in-memory changes.
        await using var reader = app.Services.CreateAsyncScope();
        var otherWork = reader.ServiceProvider.GetRequiredService<IUnitOfWork>();
        Assert.Empty(await otherWork.Movies.ListAsync(null, null, null, CancellationToken.None));
    }

    [Fact]
    public async Task CompletingAfterAnotherScopeDeletesTrackedMovieReportsConcurrencyConflict()
    {
        // Arrange
        await using var database = new SqlServerTestDatabase();
        await using var app = await CreateAppAsync(factory, database);
        var movie = await AddMovieWithRelationsAsync(app);
        await using var editor = app.Services.CreateAsyncScope();
        await using var remover = app.Services.CreateAsyncScope();
        var editWork = editor.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var removeWork = remover.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var edited = await editWork.Movies.FindForUpdateAsync(movie.Id, CancellationToken.None);
        var removed = await removeWork.Movies.FindForUpdateAsync(movie.Id, CancellationToken.None);
        Assert.NotNull(edited);
        Assert.NotNull(removed);
        edited.Title = "Edited after deletion";
        removeWork.Movies.Remove(removed);
        await removeWork.CompleteAsync(CancellationToken.None);

        // Act and assert. Data translates EF's exception into the Core contract.
        var conflict = await Assert.ThrowsAsync<PersistenceConcurrencyException>(
            () => editWork.CompleteAsync(CancellationToken.None));
        Assert.IsType<DbUpdateConcurrencyException>(conflict.InnerException);
        Assert.False(await removeWork.Movies.ExistsAsync(movie.Id, CancellationToken.None));
    }
}
