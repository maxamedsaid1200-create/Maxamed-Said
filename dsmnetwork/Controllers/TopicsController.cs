using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers;

[Route("topics")]
public class TopicsController(ApplicationDbContext db) : SiteControllerBase
{
    private const int PageSize = 9;

    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1)
    {
        SetSeo("Topics", "Analysis, reports, research and features from the DSMNETWORK editorial team.");
        return View("Index", await BuildListAsync(page));
    }

    [HttpGet("category/{slug}")]
    public async Task<IActionResult> Category(string slug, int page = 1)
    {
        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug);
        if (category is null) return NotFound();

        SetSeo(category.Name, category.Description ?? $"{category.Name} from DSMNETWORK.");
        return View("Index", await BuildListAsync(page, category: category));
    }

    [HttpGet("tag/{slug}")]
    public async Task<IActionResult> Tag(string slug, int page = 1)
    {
        var tag = await db.Tags.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug);
        if (tag is null) return NotFound();

        SetSeo($"#{tag.Name}", $"Topics tagged {tag.Name} on DSMNETWORK.");
        return View("Index", await BuildListAsync(page, tag: tag));
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var topic = await db.Topics.AsNoTracking()
            .Include(x => x.Author)
            .Include(x => x.Category)
            .Include(x => x.TopicTags).ThenInclude(x => x.Tag)
            .Include(x => x.TopicRegions).ThenInclude(x => x.Region)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Slug == slug);
        if (topic is null || !CanView(topic.Status, topic.IsLive(), "Topics", topic.Id)) return NotFound();

        var tagIds = topic.TopicTags.Select(x => x.TagId).ToList();
        var regionIds = topic.TopicRegions.Select(x => x.RegionId).ToList();
        var related = await db.Topics.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Author)
            .WhereLive()
            .Where(x => x.Id != topic.Id && (
                (topic.CategoryId != null && x.CategoryId == topic.CategoryId) ||
                x.TopicTags.Any(t => tagIds.Contains(t.TagId)) ||
                x.TopicRegions.Any(r => regionIds.Contains(r.RegionId))))
            .OrderByDescending(x => x.TopicTags.Count(t => tagIds.Contains(t.TagId)))
            .ThenByDescending(x => x.PublishedAt)
            .Take(3)
            .ToListAsync();

        SetSeo(topic.SeoTitle ?? topic.Title, topic.SeoDescription ?? topic.ShortDescription, topic.ImageUrl, "article");
        return View(new TopicDetailsViewModel
        {
            Topic = topic,
            Related = related,
            ShareUrl = Url.Action(nameof(Details), "Topics", new { slug = topic.Slug }, Request.Scheme) ?? string.Empty
        });
    }

    private async Task<TopicListViewModel> BuildListAsync(int page, Category? category = null, Tag? tag = null)
    {
        var now = DateTime.UtcNow;
        var query = db.Topics.AsNoTracking().Include(x => x.Category).Include(x => x.Author).WhereLive();
        if (category is not null) query = query.Where(x => x.CategoryId == category.Id);
        if (tag is not null) query = query.Where(x => x.TopicTags.Any(t => t.TagId == tag.Id));

        return new TopicListViewModel
        {
            Topics = await query.OrderByDescending(x => x.PublishedAt).ToPagedResultAsync(page, PageSize),
            ActiveCategory = category,
            ActiveTag = tag,
            Categories = await db.Categories.AsNoTracking()
                .Where(c => c.Topics.Any(t => t.Status == ContentStatus.Published && t.PublishedAt <= now))
                .OrderBy(c => c.Name)
                .ToListAsync(),
            PopularTags = await db.Tags.AsNoTracking()
                .Where(t => t.TopicTags.Any(tt => tt.Topic!.Status == ContentStatus.Published && tt.Topic.PublishedAt <= now))
                .OrderByDescending(t => t.TopicTags.Count)
                .ThenBy(t => t.Name)
                .Take(14)
                .ToListAsync()
        };
    }
}
