using System.Collections.Generic;

namespace MovieApi.DTOs;

/// <summary>Contains one page and the count of all items matching the same query.</summary>
/// <param name="Items">The ordered items in this page.</param>
/// <param name="TotalItems">The filtered count before paging.</param>
/// <param name="Page">The requested page and effective page size.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalItems, PageRequest Page)
{
    // Round up without an addition that could overflow when the count is large.
    public int TotalPages => (int)((TotalItems + (long)Page.PageSize - 1) / Page.PageSize);
}
