using MovieApi.DTOs;

namespace MovieApi.Repositories;

/// <summary>Describes the outcome of creating a review for a movie.</summary>
public sealed record ReviewCreationResult(ReviewCreationStatus Status, ReviewDto? Review = null);

/// <summary>Identifies the outcome of a review creation attempt.</summary>
public enum ReviewCreationStatus
{
    Created,
    MissingMovie,
    LimitReached
}
