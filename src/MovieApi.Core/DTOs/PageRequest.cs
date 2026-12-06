using System;

namespace MovieApi.DTOs;

/// <summary>Represents a validated, one-based page and its effective size.</summary>
public sealed record PageRequest
{
    public const int DefaultPageSize = 10;
    public const int MaximumPageSize = 100;

    public PageRequest(int page = 1, int pageSize = DefaultPageSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
        Page = page;
        PageSize = Math.Min(pageSize, MaximumPageSize);
    }

    public int Page { get; }
    public int PageSize { get; }

    // A valid page number can still yield an offset larger than Int32.MaxValue.
    public long Offset => (Page - 1L) * PageSize;
}
