using System.ComponentModel.DataAnnotations;

namespace MovieApi.DTOs;

/// <summary>Replacement catalog fields for a movie.</summary>
public sealed class MovieUpdateDto
{
    private string? contentRating;

    /// <summary>The required title, up to 200 characters.</summary>
    [Required]
    [StringLength(MovieFieldRules.MaximumTitleLength)]
    public string Title { get; init; } = string.Empty;

    /// <summary>The release year, from 1888 through 2100.</summary>
    [Range(MovieFieldRules.EarliestReleaseYear, MovieFieldRules.LatestReleaseYear)]
    public int Year { get; init; }

    /// <summary>The required genre, up to 100 characters.</summary>
    [Required]
    [StringLength(MovieFieldRules.MaximumGenreLength)]
    public string Genre { get; init; } = string.Empty;

    /// <summary>The runtime, from 1 through 1440 minutes.</summary>
    [Range(MovieFieldRules.MinimumRuntimeMinutes, MovieFieldRules.MaximumRuntimeMinutes)]
    public int Duration { get; init; }

    /// <summary>The optional content classification. Omission preserves the current value.</summary>
    [AllowedValues(null, "G", "PG", "PG-13", "R", "NC-17",
        ErrorMessage = "Choose G, PG, PG-13, R, NC-17, or leave the movie unrated.")]
    public string? ContentRating
    {
        get => contentRating;
        init
        {
            contentRating = value;
            // JSON deserialization calls this setter for explicit null and skips it for an omitted field.
            HasContentRating = true;
        }
    }

    internal bool HasContentRating { get; private set; }
}
