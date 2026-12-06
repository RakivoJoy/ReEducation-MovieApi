using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieApi.DTOs;

namespace MovieApi.Data;

/// <summary>Counts and slices an already filtered and ordered query in the database.</summary>
internal static class PagingQueryExtensions
{
    internal static async Task<PagedResult<T>> ToPageAsync<T>(
        this IQueryable<T> query, PageRequest page, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        // An offset beyond the count needs no SQL page query and may be too large for Skip(int).
        if (page.Offset >= total)
        {
            return new PagedResult<T>([], total, page);
        }

        var items = await query.Skip((int)page.Offset).Take(page.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, total, page);
    }
}
