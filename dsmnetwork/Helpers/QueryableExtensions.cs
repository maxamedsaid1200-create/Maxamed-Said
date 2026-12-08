using Dsmnetwork.Models;
using Dsmnetwork.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Helpers;

public static class QueryableExtensions
{
    /// <summary>
    /// Content the public may see: status is Published and the publication date has been reached.
    /// Scheduling a future publication date therefore keeps content hidden until that moment (UTC).
    /// </summary>
    public static IQueryable<T> WhereLive<T>(this IQueryable<T> query) where T : class, IPublishable
    {
        var now = DateTime.UtcNow;
        return query.Where(x => x.Status == ContentStatus.Published && x.PublishedAt <= now);
    }

    public static IQueryable<Region> WhereLive(this IQueryable<Region> query) =>
        query.Where(x => x.Status == ContentStatus.Published);

    public static IQueryable<Event> WhereLive(this IQueryable<Event> query) =>
        query.Where(x => x.Status == ContentStatus.Published);

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        var total = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = totalPages
        };
    }

    public static bool IsLive(this IPublishable item) =>
        item.Status == ContentStatus.Published && item.PublishedAt <= DateTime.UtcNow;
}
