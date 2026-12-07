using MovieApi.DTOs;

namespace MovieApi.Service.Contracts;

/// <summary>Describes a movie write outcome for both HTTP and Blazor callers.</summary>
public sealed record MovieWriteResult(
    MovieWriteStatus Status, MovieDto? Movie = null, string? GenreError = null, string? BudgetError = null,
    string? CastError = null);

/// <summary>Identifies the observable outcome of a movie catalog write.</summary>
public enum MovieWriteStatus
{
    Saved,
    Missing,
    InvalidGenres,
    Conflict,
    InvalidPatch,
    InvalidBudget,
    InvalidCast,
    DuplicateTitle
}
