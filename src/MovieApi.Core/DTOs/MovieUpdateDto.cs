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

    /// <summary>One or more existing catalog genre names.</summary>
    [Required]
    [MinLength(1, ErrorMessage = "Select at least one genre.")]
    public string[] Genres { get; init; } = [];

    /// <summary>The runtime, from 1 through 1440 minutes.</summary>
    [Range(MovieFieldRules.MinimumRuntimeMinutes, MovieFieldRules.MaximumRuntimeMinutes)]
    public int Duration { get; init; }

    /// <summary>The optional content classification. Omission preserves the current value.</summary>
    [AllowedValues(null, MovieFieldRules.GeneralAudiences, MovieFieldRules.ParentalGuidance,
        MovieFieldRules.ParentsStronglyCautioned, MovieFieldRules.Restricted, MovieFieldRules.AdultsOnly,
        ErrorMessage = MovieFieldRules.ContentRatingError)]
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

    private bool HasContentRating { get; set; }

    /// <summary>Reports whether the request supplied a rating, including an explicit null.</summary>
    /// <param name="rating">The supplied value, or null.</param>
    /// <returns>True when the rating field was supplied.</returns>
    public bool TryGetContentRating(out string? rating)
    {
        rating = contentRating;
        return HasContentRating;
    }
}
