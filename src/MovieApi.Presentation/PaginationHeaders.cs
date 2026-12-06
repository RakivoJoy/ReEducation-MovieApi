using System.Text.Json;
using Microsoft.AspNetCore.Http;
using MovieApi.DTOs;

namespace MovieApi.Presentation;

/// <summary>Writes pagination metadata while preserving each endpoint's JSON array body.</summary>
internal static class PaginationHeaders
{
    internal static void Write<T>(HttpResponse response, PagedResult<T> result)
    {
        response.Headers["X-Pagination"] = JsonSerializer.Serialize(new
        {
            totalItems = result.TotalItems,
            currentPage = result.Page.Page,
            totalPages = result.TotalPages,
            pageSize = result.Page.PageSize
        });
    }
}
