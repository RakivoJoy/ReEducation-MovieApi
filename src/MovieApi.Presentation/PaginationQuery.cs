using System.ComponentModel.DataAnnotations;
using MovieApi.DTOs;

namespace MovieApi.Presentation;

/// <summary>Binds and validates the paging parameters shared by HTTP list endpoints.</summary>
public sealed class PaginationQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, int.MaxValue)]
    public int PageSize { get; init; } = PageRequest.DefaultPageSize;

    public PageRequest ToPageRequest() => new(Page, PageSize);
}
