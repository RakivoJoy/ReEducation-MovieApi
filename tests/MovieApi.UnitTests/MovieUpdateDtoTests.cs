using System;
using System.Text.Json;
using MovieApi.DTOs;
using Xunit;

namespace MovieApi.UnitTests;

public sealed class MovieUpdateDtoTests
{
    [Theory]
    [InlineData("{}", false, null)]
    [InlineData("""{"ContentRating":null}""", true, null)]
    [InlineData("""{"ContentRating":"PG"}""", true, "PG")]
    public void DeserializationPreservesRatingFieldPresence(string json, bool supplied, string? rating)
    {
        var update = JsonSerializer.Deserialize<MovieUpdateDto>(json)!;

        Assert.Equal(supplied, update.TryGetContentRating(out var actual));
        Assert.Equal(rating, actual);
        Assert.DoesNotContain("HasContentRating", JsonSerializer.Serialize(update), StringComparison.Ordinal);
    }
}
