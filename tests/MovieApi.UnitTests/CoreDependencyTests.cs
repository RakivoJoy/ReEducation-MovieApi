using System;
using MovieApi.Models;
using Xunit;

namespace MovieApi.UnitTests;

public sealed class CoreDependencyTests
{
    [Fact]
    public void MovieEntitiesLiveInCoreWithoutWebOrPersistenceDependencies()
    {
        var core = typeof(Movie).Assembly;
        var entities = new[] { typeof(Movie), typeof(MovieDetails), typeof(Actor), typeof(MovieActor), typeof(Review) };

        Assert.Equal("MovieApi.Core", core.GetName().Name);
        Assert.All(entities, entity => Assert.Same(core, entity.Assembly));
        Assert.DoesNotContain(core.GetReferencedAssemblies(), reference =>
            reference.Name?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true
            || reference.Name?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true);
    }
}
