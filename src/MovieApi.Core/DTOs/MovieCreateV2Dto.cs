using System.ComponentModel.DataAnnotations;

namespace MovieApi.DTOs;

/// <summary>Describes a movie creation request with nested release information.</summary>
public sealed class MovieCreateV2Dto
{
    [Required]
    [StringLength(MovieFieldRules.MaximumTitleLength)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MinLength(1, ErrorMessage = "Select at least one genre.")]
    public string[] Genres { get; set; } = [];

    [AllowedValues(null, MovieFieldRules.GeneralAudiences, MovieFieldRules.ParentalGuidance,
        MovieFieldRules.ParentsStronglyCautioned, MovieFieldRules.Restricted, MovieFieldRules.AdultsOnly,
        ErrorMessage = MovieFieldRules.ContentRatingError)]
    public string? ContentRating { get; set; }

    [Required]
    public required MovieReleaseDto Release { get; set; }
}

/// <summary>Groups the release year and runtime required by a v2 creation request.</summary>
public sealed class MovieReleaseDto
{
    [Required]
    [Range(MovieFieldRules.EarliestReleaseYear, MovieFieldRules.LatestReleaseYear)]
    public required int Year { get; set; }

    [Required]
    [Range(MovieFieldRules.MinimumRuntimeMinutes, MovieFieldRules.MaximumRuntimeMinutes)]
    public required int Duration { get; set; }
}
