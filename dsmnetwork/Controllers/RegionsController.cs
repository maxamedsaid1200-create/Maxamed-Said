using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers;

[Route("regions")]
public class RegionsController(ApplicationDbContext db, ContentService content) : SiteControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var regions = await db.Regions.AsNoTracking()
            .Include(x => x.ParentRegion)
            .WhereLive()
            .OrderBy(x => x.Name)
            .ToListAsync();

        var groups = new[]
            {
                (Type: RegionType.Global, Heading: "Global"),
                (Type: RegionType.Continent, Heading: "Continents"),
                (Type: RegionType.RegionalGroup, Heading: "Regional groups"),
                (Type: RegionType.Country, Heading: "Countries")
            }
            .Select(g => new RegionGroup { Type = g.Type, Heading = g.Heading, Regions = regions.Where(r => r.Type == g.Type).ToList() })
            .Where(g => g.Regions.Count > 0)
            .ToList();

        SetSeo("Regions", "Explore DSMNETWORK's programs, analysis and events by continent, regional group and country.");
        return View(groups);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var region = await db.Regions.AsNoTracking()
            .Include(x => x.ParentRegion)
            .FirstOrDefaultAsync(x => x.Slug == slug);
        if (region is null) return NotFound();
        if (!CanView(region.Status, region.Status == ContentStatus.Published, "Regions", region.Id)) return NotFound();
        if (region.ParentRegion is { Status: not ContentStatus.Published }) region.ParentRegion = null;

        // Content attached to a sub-region (e.g. Kenya) also appears on its parent (e.g. East Africa).
        var regionIds = await content.GetRegionTreeIdsAsync(region.Id);
        var now = DateTime.UtcNow;

        var topics = await db.Topics.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Author)
            .WhereLive()
            .Where(x => x.TopicRegions.Any(r => regionIds.Contains(r.RegionId)))
            .OrderByDescending(x => x.IsFeatured)
            .ThenByDescending(x => x.PublishedAt)
            .Take(12)
            .ToListAsync();

        var events = db.Events.AsNoTracking()
            .Include(x => x.Category)
            .WhereLive()
            .Where(x => x.EventRegions.Any(r => regionIds.Contains(r.RegionId)));

        var model = new RegionDetailsViewModel
        {
            Region = region,
            SubRegions = await db.Regions.AsNoTracking().WhereLive()
                .Where(x => x.ParentRegionId == region.Id)
                .OrderBy(x => x.Name)
                .ToListAsync(),
            Programs = await db.Programs.AsNoTracking()
                .Include(x => x.Category)
                .Include(x => x.Episodes.Where(e => e.Status == ContentStatus.Published && e.PublishedAt <= now))
                .WhereLive()
                .Where(x => x.ProgramRegions.Any(r => regionIds.Contains(r.RegionId)))
                .OrderByDescending(x => x.PublishedAt)
                .Take(6)
                .ToListAsync(),
            Topics = topics.Take(3).ToList(),
            Articles = topics.Skip(3).ToList(),
            UpcomingEvents = await events.Where(x => (x.EndAt ?? x.StartAt) >= now).OrderBy(x => x.StartAt).Take(4).ToListAsync(),
            PastEvents = await events.Where(x => (x.EndAt ?? x.StartAt) < now).OrderByDescending(x => x.StartAt).Take(3).ToListAsync()
        };

        SetSeo(region.SeoTitle ?? region.Name, region.SeoDescription ?? region.Summary ?? region.Description, region.ImageUrl);
        return View(model);
    }
}
