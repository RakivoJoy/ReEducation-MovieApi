using System.ComponentModel.DataAnnotations;

namespace MovieApi.DTOs;

/// <summary>
/// Holds the editable movie state while a partial update is applied and validated.
/// </summary>
public sealed class MoviePatchDto
{
    [Required]
    [StringLength(MovieFieldRules.MaximumTitleLength)]
    public string Title { get; set; } = string.Empty;

    [Range(MovieFieldRules.EarliestReleaseYear, MovieFieldRules.LatestReleaseYear)]
    public int Year { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Select at least one genre.")]
    public string[] Genres { get; set; } = [];

    [Range(MovieFieldRules.MinimumRuntimeMinutes, MovieFieldRules.MaximumRuntimeMinutes)]
    public int Duration { get; set; }

    [AllowedValues(null, MovieFieldRules.GeneralAudiences, MovieFieldRules.ParentalGuidance,
        MovieFieldRules.ParentsStronglyCautioned, MovieFieldRules.Restricted, MovieFieldRules.AdultsOnly,
        ErrorMessage = MovieFieldRules.ContentRatingError)]
    public string? ContentRating { get; set; }

    public MovieDetailsPatchDto? Details { get; set; }
}

/// <summary>
/// Holds editable details without exposing their database identifiers or relationships.
/// </summary>
public sealed class MovieDetailsPatchDto
{
    [Required]
    public string Synopsis { get; set; } = string.Empty;

    [Required]
    public string Language { get; set; } = string.Empty;

    public decimal Budget { get; set; }
}
