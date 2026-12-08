using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers;

[Route("search")]
public class SearchController(ApplicationDbContext db, ContentService content) : SiteControllerBase
{
    private const int PageSize = 10;
    private static readonly string[] Types = ["all", "programs", "topics", "regions", "events"];

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, string? type, string? category, string? region,
        DateTime? from, DateTime? to, int page = 1)
    {
        q = q?.Trim();
        type = Types.Contains(type?.ToLowerInvariant()) ? type!.ToLowerInvariant() : "all";
        if (from > to) (from, to) = (to, from);

        // Any query, filter or explicit content type (e.g. /search?type=topics) shows results.
        var hasCriteria = !string.IsNullOrWhiteSpace(q) || !string.IsNullOrWhiteSpace(category) ||
                          !string.IsNullOrWhiteSpace(region) || from.HasValue || to.HasValue ||
                          Request.Query.ContainsKey("type");

        var categories = await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var regions = await db.Regions.AsNoTracking().WhereLive().OrderBy(x => x.Name).ToListAsync();

        SetSeo(string.IsNullOrWhiteSpace(q) ? "Search" : $"Search results for “{q}”", "Search programs, topics, regions and events on DSMNETWORK.");
        ViewData["NoIndex"] = true;

        if (!hasCriteria)
        {
            return View(new SearchViewModel { Type = type, Categories = categories, Regions = regions });
        }

        var categoryId = categories.FirstOrDefault(x => x.Slug == category)?.Id;
        var regionEntity = regions.FirstOrDefault(x => x.Slug == region);
        var regionIds = regionEntity is null ? null : await content.GetRegionTreeIdsAsync(regionEntity.Id);
        // Dates are stored as UTC; date-picker values arrive without a kind, so mark them as UTC.
        DateTime? fromUtc = from.HasValue ? DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc) : null;
        DateTime? toExclusive = to.HasValue ? DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Utc) : null;

        // Case-insensitive text matching (PostgreSQL ILIKE).
        var hasText = !string.IsNullOrWhiteSpace(q);
        var p = hasText ? SearchPattern.Contains(q!) : string.Empty;
        const string esc = SearchPattern.Escape;

        // Each content type is filtered in SQL and projected to the same shape...
        var programs = db.Programs.AsNoTracking().WhereLive();
        if (hasText) programs = programs.Where(x => EF.Functions.ILike(x.Title, p, esc) || EF.Functions.ILike(x.ShortDescription, p, esc) || (x.FullDescription != null && EF.Functions.ILike(x.FullDescription, p, esc)));
        if (categoryId.HasValue) programs = programs.Where(x => x.CategoryId == categoryId);
        if (regionIds is not null) programs = programs.Where(x => x.ProgramRegions.Any(r => regionIds.Contains(r.RegionId)));
        if (fromUtc.HasValue) programs = programs.Where(x => x.PublishedAt >= fromUtc.Value);
        if (toExclusive.HasValue) programs = programs.Where(x => x.PublishedAt < toExclusive.Value);

        var topics = db.Topics.AsNoTracking().WhereLive();
        if (hasText) topics = topics.Where(x => EF.Functions.ILike(x.Title, p, esc) || EF.Functions.ILike(x.ShortDescription, p, esc) || EF.Functions.ILike(x.Content, p, esc));
        if (categoryId.HasValue) topics = topics.Where(x => x.CategoryId == categoryId);
        if (regionIds is not null) topics = topics.Where(x => x.TopicRegions.Any(r => regionIds.Contains(r.RegionId)));
        if (fromUtc.HasValue) topics = topics.Where(x => x.PublishedAt >= fromUtc.Value);
        if (toExclusive.HasValue) topics = topics.Where(x => x.PublishedAt < toExclusive.Value);

        var events = db.Events.AsNoTracking().WhereLive();
        if (hasText) events = events.Where(x => EF.Functions.ILike(x.Title, p, esc) || EF.Functions.ILike(x.ShortDescription, p, esc) || (x.Location != null && EF.Functions.ILike(x.Location, p, esc)));
        if (categoryId.HasValue) events = events.Where(x => x.CategoryId == categoryId);
        if (regionIds is not null) events = events.Where(x => x.EventRegions.Any(r => regionIds.Contains(r.RegionId)));
        if (fromUtc.HasValue) events = events.Where(x => x.StartAt >= fromUtc.Value);
        if (toExclusive.HasValue) events = events.Where(x => x.StartAt < toExclusive.Value);

        // Regions have no category or publication date, so they are left out when those filters are used.
        var regionQuery = db.Regions.AsNoTracking().WhereLive();
        var regionsApplicable = !categoryId.HasValue && !from.HasValue && !to.HasValue;
        if (!regionsApplicable) regionQuery = regionQuery.Where(x => false);
        if (hasText) regionQuery = regionQuery.Where(x => EF.Functions.ILike(x.Name, p, esc) || (x.Summary != null && EF.Functions.ILike(x.Summary, p, esc)) || (x.Countries != null && EF.Functions.ILike(x.Countries, p, esc)));
        if (regionIds is not null) regionQuery = regionQuery.Where(x => regionIds.Contains(x.Id));

        var programCards = programs.Select(x => new ContentCard
        {
            Type = "Program", Title = x.Title, Slug = x.Slug, Summary = x.ShortDescription, ImageUrl = x.ImageUrl,
            Category = x.Category != null ? x.Category.Name : null, Date = x.PublishedAt
        });
        var topicCards = topics.Select(x => new ContentCard
        {
            Type = "Topic", Title = x.Title, Slug = x.Slug, Summary = x.ShortDescription, ImageUrl = x.ImageUrl,
            Category = x.Category != null ? x.Category.Name : null, Date = x.PublishedAt
        });
        var eventCards = events.Select(x => new ContentCard
        {
            Type = "Event", Title = x.Title, Slug = x.Slug, Summary = x.ShortDescription, ImageUrl = x.ImageUrl,
            Category = x.Category != null ? x.Category.Name : null, Date = x.StartAt
        });
        var regionCards = regionQuery.Select(x => new ContentCard
        {
            Type = "Region", Title = x.Name, Slug = x.Slug, Summary = x.Summary ?? string.Empty, ImageUrl = x.ImageUrl,
            Category = null, Date = (DateTime?)null
        });

        var counts = new Dictionary<string, int>
        {
            ["programs"] = await programs.CountAsync(),
            ["topics"] = await topics.CountAsync(),
            ["regions"] = await regionQuery.CountAsync(),
            ["events"] = await events.CountAsync()
        };
        counts["all"] = counts.Values.Sum();

        // ...then paged in the database. A single type is paged directly; for "all", each type returns at most
        // page × pageSize rows (already filtered and sorted in SQL) which are merged to build the requested page.
        PagedResult<ContentCard> paged;
        if (type == "all")
        {
            var total = counts["all"];
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);
            var take = page * PageSize;

            var merged = new List<ContentCard>();
            merged.AddRange(await programCards.OrderByDescending(x => x.Date).Take(take).ToListAsync());
            merged.AddRange(await topicCards.OrderByDescending(x => x.Date).Take(take).ToListAsync());
            merged.AddRange(await eventCards.OrderByDescending(x => x.Date).Take(take).ToListAsync());
            merged.AddRange(await regionCards.OrderBy(x => x.Title).Take(take).ToListAsync());

            paged = new PagedResult<ContentCard>
            {
                Items = merged
                    .OrderByDescending(x => x.Date.HasValue)
                    .ThenByDescending(x => x.Date)
                    .ThenBy(x => x.Title)
                    .Skip((page - 1) * PageSize)
                    .Take(PageSize)
                    .ToList(),
                Page = page,
                PageSize = PageSize,
                TotalCount = total,
                TotalPages = totalPages
            };
        }
        else
        {
            var results = type switch
            {
                "programs" => programCards.OrderByDescending(x => x.Date),
                "topics" => topicCards.OrderByDescending(x => x.Date),
                "events" => eventCards.OrderByDescending(x => x.Date),
                _ => regionCards.OrderBy(x => x.Title)
            };
            paged = await results.ThenBy(x => x.Title).ToPagedResultAsync(page, PageSize);
        }
        foreach (var card in paged.Items) card.Url = CardUrl(card);

        return View(new SearchViewModel
        {
            Q = q,
            Type = type,
            Category = category,
            Region = region,
            From = from,
            To = to,
            Results = paged,
            TypeCounts = counts,
            Categories = categories,
            Regions = regions,
            HasCriteria = true
        });
    }
}
