using MovieApi.DTOs;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Xunit;

namespace MovieApi.UnitTests;

/// <summary>Verifies the genre collection contract independently of ASP.NET Core and SQL Server.</summary>
public class MovieGenreContractTests
{
    [Theory]
    [InlineData("{}")]
    [InlineData("""{"genres":[]}""")]
    [InlineData("""{"genres":null}""")]
    public void CreateRequiresAtLeastOneGenre(string json)
    {
        var input = JsonSerializer.Deserialize<MovieCreateDto>(json, JsonSerializerOptions.Web)!;
        input.Title = "Festival film";
        input.Year = 2024;
        input.Duration = 110;
        var errors = new List<ValidationResult>();

        Assert.False(Validator.TryValidateObject(input, new ValidationContext(input), errors, validateAllProperties: true));
        Assert.Contains(nameof(input.Genres), Assert.Single(errors).MemberNames);
    }

    [Fact]
    public void UpdateRequiresAReplacementGenreCollection()
    {
        var input = new MovieUpdateDto { Title = "Festival film", Year = 2024, Duration = 110 };
        var errors = new List<ValidationResult>();

        Assert.False(Validator.TryValidateObject(input, new ValidationContext(input), errors, validateAllProperties: true));
        Assert.Contains(nameof(input.Genres), Assert.Single(errors).MemberNames);
    }

    [Fact]
    public void CreateAcceptsMultipleGenreChoices()
    {
        var input = new MovieCreateDto
        {
            Title = "Festival film", Year = 2024, Duration = 110, Genres = ["Drama", "Documentary"]
        };
        var errors = new List<ValidationResult>();

        Assert.True(Validator.TryValidateObject(input, new ValidationContext(input), errors, validateAllProperties: true));
        Assert.Empty(errors);
    }

    [Fact]
    public void SummarySerializesGenresAsAnArray()
    {
        var summary = new MovieDto(1, "Festival film", 2024, ["Documentary", "Drama"], 110);

        using var json = JsonSerializer.SerializeToDocument(summary, JsonSerializerOptions.Web);

        var names = json.RootElement.GetProperty("genres");
        Assert.Equal(JsonValueKind.Array, names.ValueKind);
        Assert.Equal(2, names.GetArrayLength());
        Assert.False(json.RootElement.TryGetProperty("genre", out _));
    }
}

/// <summary>Verifies how update requests distinguish missing and null fields.</summary>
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

/// <summary>Verifies the calculated Fahrenheit value exposed by the forecast model.</summary>
public class WeatherForecastTests
{
    [Theory]
    [InlineData(-40, -40)]
    [InlineData(0, 32)]
    [InlineData(100, 212)]
    public void TemperatureFConvertsCelsiusToFahrenheit(int celsius, int expectedFahrenheit)
    {
        var forecast = new WeatherForecast { TemperatureC = celsius };

        Assert.Equal(expectedFahrenheit, forecast.TemperatureF);
    }
}
