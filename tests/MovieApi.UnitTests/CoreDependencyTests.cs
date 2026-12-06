using System;
using MovieApi.Controllers;
using MovieApi.Models;
using MovieApi.Service.Contracts;
using MovieApi.Services;
using Xunit;

namespace MovieApi.UnitTests;

/// <summary>Checks the dependency direction of the catalog layers.</summary>
public sealed class CoreDependencyTests
{
    [Fact]
    public void MovieEntitiesLiveInCoreWithoutWebOrPersistenceDependencies()
    {
        var core = typeof(Movie).Assembly;
        var entities = new[] { typeof(Movie), typeof(MovieDetails), typeof(Actor), typeof(MovieActor), typeof(Review), typeof(Genre), typeof(MovieGenre) };

        Assert.Equal("MovieApi.Core", core.GetName().Name);
        Assert.All(entities, entity => Assert.Same(core, entity.Assembly));
        Assert.DoesNotContain(core.GetReferencedAssemblies(), reference =>
            reference.Name?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true
            || reference.Name?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void ServiceContractsUseCoreWithoutDependingOnImplementationProjects()
    {
        var references = typeof(IMovieService).Assembly.GetReferencedAssemblies();

        Assert.Contains(references, reference => reference.Name == "MovieApi.Core");
        Assert.DoesNotContain(references, reference =>
            reference.Name is "MovieApi.Data" or "MovieApi.Services" or "MovieApi.Presentation");
    }

    [Fact]
    public void ControllersUseServiceContractsWithoutDependingOnPersistence()
    {
        var references = typeof(MoviesController).Assembly.GetReferencedAssemblies();

        Assert.Contains(references, reference => reference.Name == "MovieApi.Service.Contracts");
        Assert.DoesNotContain(references, reference =>
            reference.Name is "MovieApi.Data" or "MovieApi.Services"
            || reference.Name?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void ServiceImplementationUsesContractsAndCoreWithoutWebOrEfReferences()
    {
        var references = typeof(MovieCatalog).Assembly.GetReferencedAssemblies();

        Assert.Contains(references, reference => reference.Name == "MovieApi.Service.Contracts");
        Assert.Contains(references, reference => reference.Name == "MovieApi.Core");
        Assert.DoesNotContain(references, reference =>
            reference.Name is "MovieApi.Data" or "MovieApi.Presentation"
            || reference.Name?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true
            || reference.Name?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true);
    }
}
