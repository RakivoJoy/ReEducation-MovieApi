using System.ComponentModel.DataAnnotations;

namespace MovieApi.DTOs;

/// <summary>Catalog fields for a new movie.</summary>
public sealed class MovieCreateDto
{
    /// <summary>The required title, up to 200 characters.</summary>
    [Required]
    [StringLength(MovieFieldRules.MaximumTitleLength)]
    public string Title { get; set; } = string.Empty;

    /// <summary>The release year, from 1888 through 2100.</summary>
    [Range(MovieFieldRules.EarliestReleaseYear, MovieFieldRules.LatestReleaseYear)]
    public int Year { get; set; }

    /// <summary>The required genre, up to 100 characters.</summary>
    [Required]
    [StringLength(MovieFieldRules.MaximumGenreLength)]
    public string Genre { get; set; } = string.Empty;

    /// <summary>The runtime, from 1 through 1440 minutes.</summary>
    [Range(MovieFieldRules.MinimumRuntimeMinutes, MovieFieldRules.MaximumRuntimeMinutes)]
    public int Duration { get; set; }

    /// <summary>The optional film content classification.</summary>
    [AllowedValues(null, "G", "PG", "PG-13", "R", "NC-17",
        ErrorMessage = "Choose G, PG, PG-13, R, NC-17, or leave the movie unrated.")]
    public string? ContentRating { get; set; }
}
