using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using MovieApi.DTOs;
using MovieApi.Models;
using MovieApi.Repositories;
using MovieApi.Service.Contracts;
using MovieApi.Services;
using Xunit;

namespace MovieApi.UnitTests;

/// <summary>
/// Checks movie edits against the final combination of genres, budget and cast.
/// Rejected input must leave the tracked movie untouched.
/// </summary>
public class MovieEditTests
{
    private readonly EditStore store = new();
    private readonly MovieCatalog service;

    public MovieEditTests()
    {
        service = new MovieCatalog(store, NullLogger<MovieCatalog>.Instance);
    }

    [Fact]
    public async Task PatchCanLowerBudgetAndAddDocumentaryInTheSameEdit()
    {
        // Arrange
        store.CastSize = 10;
        var version = store.Movie.CatalogVersion;

        // Act
        var result = await service.PatchAsync(1, edit =>
        {
            edit.Genres = ["Drama", "Documentary"];
            edit.Details!.Budget = 1_000_000m;
            return true;
        }, CancellationToken.None);

        // Assert
        Assert.Equal(MovieWriteStatus.Saved, result.Status);
        Assert.Equal(1_000_000m, store.Movie.Details!.Budget);
        Assert.Contains(store.Movie.Genres, genre => genre.Name == "Documentary");
        Assert.NotEqual(version, store.Movie.CatalogVersion);
        Assert.Equal(1, store.Saves);
    }

    [Theory]
    [InlineData(10, MovieWriteStatus.Saved)]
    [InlineData(11, MovieWriteStatus.InvalidGenres)]
    public async Task AddingDocumentaryChecksTheExistingCast(int castSize, MovieWriteStatus expected)
    {
        // Arrange
        store.CastSize = castSize;
        store.Movie.Details!.Budget = 0;
        var request = Replacement("Drama", "Documentary");

        // Act
        var result = await service.UpdateAsync(1, request, CancellationToken.None);

        // Assert
        Assert.Equal(expected, result.Status);
        Assert.Equal(expected == MovieWriteStatus.Saved ? 1 : 0, store.Saves);
    }

    [Fact]
    public async Task ReplacementCannotBypassTheBudgetLimitByOmittingDetails()
    {
        // Arrange
        var request = Replacement("Documentary");
        var version = store.Movie.CatalogVersion;

        // Act
        var result = await service.UpdateAsync(1, request, CancellationToken.None);

        // Assert
        Assert.Equal(MovieWriteStatus.InvalidBudget, result.Status);
        AssertUnchanged(version);
    }

    [Theory]
    [InlineData("Unknown", true, MovieWriteStatus.InvalidGenres)]
    [InlineData("Drama", false, MovieWriteStatus.InvalidPatch)]
    public async Task RejectedPatchDiscardsChangesToBothMovieAndDetails(
        string genre, bool validDocument, MovieWriteStatus expected)
    {
        // Arrange
        var version = store.Movie.CatalogVersion;

        // Act
        var result = await service.PatchAsync(1, edit =>
        {
            edit.Title = "Changed";
            edit.Genres = ["Drama", genre];
            edit.Details!.Budget = 42;
            return validDocument;
        }, CancellationToken.None);

        // Assert
        Assert.Equal(expected, result.Status);
        AssertUnchanged(version);
    }

    [Theory]
    [InlineData(-1, MovieWriteStatus.InvalidBudget)]
    [InlineData(0, MovieWriteStatus.Saved)]
    [InlineData(1_000_001, MovieWriteStatus.Saved)]
    public async Task DramaAllowsBudgetsAboveTheDocumentaryLimitButNeverNegative(
        int budget, MovieWriteStatus expected)
    {
        // Arrange
        var version = store.Movie.CatalogVersion;

        // Act
        var result = await service.PatchAsync(1, edit =>
        {
            edit.Details!.Budget = budget;
            return true;
        }, CancellationToken.None);

        // Assert
        Assert.Equal(expected, result.Status);
        if (expected == MovieWriteStatus.Saved)
        {
            Assert.Equal((decimal)budget, store.Movie.Details!.Budget);
            Assert.Equal(1, store.Saves);
        }
        else
        {
            AssertUnchanged(version);
        }
    }

    [Fact]
    public async Task PatchAcceptsTheLargestStorableBudget()
    {
        // Arrange
        const decimal maximum = 999_999_999_999_999.9999m;

        // Act
        var result = await service.PatchAsync(1, edit =>
        {
            edit.Details!.Budget = maximum;
            return true;
        }, CancellationToken.None);

        // Assert
        Assert.Equal(MovieWriteStatus.Saved, result.Status);
        Assert.Equal(maximum, store.Movie.Details!.Budget);
        Assert.Equal(1, store.Saves);
    }

    [Fact]
    public async Task PatchRejectsTheFirstBudgetBeyondStoragePrecision()
    {
        // Arrange
        var version = store.Movie.CatalogVersion;

        // Act
        var result = await service.PatchAsync(1, edit =>
        {
            edit.Details!.Budget = 1_000_000_000_000_000m;
            return true;
        }, CancellationToken.None);

        // Assert
        Assert.Equal(MovieWriteStatus.InvalidBudget, result.Status);
        AssertUnchanged(version);
    }

    [Fact]
    public async Task ReplacementPreservesOmittedRatingAndCollapsesRepeatedGenreLinks()
    {
        // Arrange
        var request = Replacement("Drama", " Drama ");

        // Act
        var result = await service.UpdateAsync(1, request, CancellationToken.None);

        // Assert
        Assert.Equal(MovieWriteStatus.Saved, result.Status);
        Assert.Equal("Replacement", store.Movie.Title);
        Assert.Equal("PG", store.Movie.ContentRating);
        Assert.Equal("Drama", Assert.Single(store.Movie.Genres).Name);
    }

    [Theory]
    [InlineData(true, MovieWriteStatus.Conflict)]
    [InlineData(false, MovieWriteStatus.Missing)]
    public async Task FailedConcurrentEditDistinguishesAChangedMovieFromADeletedOne(
        bool stillExists, MovieWriteStatus expected)
    {
        // Arrange
        store.SaveFailure = new PersistenceConcurrencyException();
        store.ExistsAfterConflict = stillExists;

        // Act
        var result = await service.UpdateAsync(1, Replacement("Drama"), CancellationToken.None);

        // Assert
        Assert.Equal(expected, result.Status);
    }

    [Fact]
    public async Task TitleCollisionAtSaveReturnsDuplicateTitle()
    {
        // Arrange
        store.SaveFailure = new DuplicateMovieTitleException();

        // Act
        var result = await service.UpdateAsync(1, Replacement("Drama"), CancellationToken.None);

        // Assert
        Assert.Equal(MovieWriteStatus.DuplicateTitle, result.Status);
    }

    private void AssertUnchanged(Guid version)
    {
        Assert.Equal(0, store.Saves);
        Assert.Equal(version, store.Movie.CatalogVersion);
        Assert.Equal("Original", store.Movie.Title);
        Assert.Equal("Drama", Assert.Single(store.Movie.Genres).Name);
        Assert.Equal(1_000_000.0001m, store.Movie.Details!.Budget);
    }

    private static MovieUpdateDto Replacement(params string[] genres) =>
        new() { Title = "Replacement", Year = 2024, Duration = 90, Genres = genres };

    /// <summary>
    /// Supplies a tracked drama just above the documentary budget limit.
    /// Save failures represent outcomes reported by the persistence layer.
    /// </summary>
    private sealed class EditStore : IUnitOfWork, IMovieRepository, ICastAssignmentRepository
    {
        private readonly Genre documentary = new() { Id = 2, Name = "Documentary" };
        private readonly Genre drama = new() { Id = 1, Name = "Drama" };

        public EditStore()
        {
            Movie.Genres.Add(drama);
        }

        public Movie Movie { get; } = new()
        {
            Id = 1, Title = "Original", Year = 2024, Duration = 90, ContentRating = "PG",
            Details = new MovieDetails { Synopsis = "Original", Language = "English", Budget = 1_000_000.0001m }
        };

        public int CastSize { get; set; }
        public int Saves { get; private set; }
        public Exception? SaveFailure { get; set; }
        public bool ExistsAfterConflict { get; set; }
        public IMovieRepository Movies => this;
        public ICastAssignmentRepository CastAssignments => this;

        public ValueTask<Movie?> FindForUpdateAsync(int id, CancellationToken cancellationToken) =>
            new(id == Movie.Id ? Movie : null);

        public Task<Genre?> FindGenreAsync(string name, CancellationToken cancellationToken) =>
            Task.FromResult(name switch { "Drama" => drama, "Documentary" => documentary, _ => null });

        public Task<int> CountAsync(int movieId, CancellationToken cancellationToken) => Task.FromResult(CastSize);
        public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) => Task.FromResult(ExistsAfterConflict);

        public Task CompleteAsync(CancellationToken cancellationToken)
        {
            if (SaveFailure is not null)
            {
                return Task.FromException(SaveFailure);
            }

            Saves++;
            return Task.CompletedTask;
        }

        public IActorRepository Actors => throw new NotSupportedException();
        public IReviewRepository Reviews => throw new NotSupportedException();
        public void Add(Movie movie) => throw new NotSupportedException();
        public void Remove(Movie movie) => throw new NotSupportedException();
        public Task<Movie?> FindWithCastForUpdateAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<string[]> ListGenreNamesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<MovieDto?> FindSummaryAsync(int id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<MovieDetailDto?> FindDetailAsync(int id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<PagedResult<MovieDto>> ListAsync(string? genre, int? year, string? actor, PageRequest page,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<(List<Movie> Items, int Total)> ReadPageAsync(string? title, int startIndex, int? count,
            Func<IQueryable<Movie>, IOrderedQueryable<Movie>> sort, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<CastAssignmentResult> AssignRoleAsync(int movieId, int actorId, string role,
            Func<IEnumerable<Genre>, int?> castLimit, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
