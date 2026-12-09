using MovieApi.DTOs;

namespace MovieApi.Presentation;

/// <summary>Describes the effective settings and totals for a page of API results.</summary>
public sealed record PaginationMetadata(int TotalItems, int CurrentPage, int TotalPages, int PageSize)
{
    internal static PaginationMetadata From<T>(PagedResult<T> result) =>
        new(result.TotalItems, result.Page.Page, result.TotalPages, result.Page.PageSize);
}
