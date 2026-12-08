using Dsmnetwork.Data;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class DashboardController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index()
    {
        var breakdown = new List<StatusBreakdown>
        {
            new("Programs", "bi-collection-play", "Programs",
                await Db.Programs.CountAsync(x => x.Status == ContentStatus.Published),
                await Db.Programs.CountAsync(x => x.Status == ContentStatus.Draft),
                await Db.Programs.CountAsync(x => x.Status == ContentStatus.Archived)),
            new("Episodes", "bi-play-btn", "Episodes",
                await Db.ProgramEpisodes.CountAsync(x => x.Status == ContentStatus.Published),
                await Db.ProgramEpisodes.CountAsync(x => x.Status == ContentStatus.Draft),
                await Db.ProgramEpisodes.CountAsync(x => x.Status == ContentStatus.Archived)),
            new("Topics", "bi-journal-text", "Topics",
                await Db.Topics.CountAsync(x => x.Status == ContentStatus.Published),
                await Db.Topics.CountAsync(x => x.Status == ContentStatus.Draft),
                await Db.Topics.CountAsync(x => x.Status == ContentStatus.Archived)),
            new("Regions", "bi-globe-americas", "Regions",
                await Db.Regions.CountAsync(x => x.Status == ContentStatus.Published),
                await Db.Regions.CountAsync(x => x.Status == ContentStatus.Draft),
                await Db.Regions.CountAsync(x => x.Status == ContentStatus.Archived)),
            new("Events", "bi-calendar-event", "Events",
                await Db.Events.CountAsync(x => x.Status == ContentStatus.Published),
                await Db.Events.CountAsync(x => x.Status == ContentStatus.Draft),
                await Db.Events.CountAsync(x => x.Status == ContentStatus.Archived))
        };

        var recent = new List<ActivityItem>();
        recent.AddRange(await Db.Programs.AsNoTracking().OrderByDescending(x => x.UpdatedAt).Take(6)
            .Select(x => new ActivityItem { Id = x.Id, Controller = "Programs", Type = "Program", Icon = "bi-collection-play", Title = x.Title, Status = x.Status, UpdatedAt = x.UpdatedAt })
            .ToListAsync());
        recent.AddRange(await Db.ProgramEpisodes.AsNoTracking().OrderByDescending(x => x.UpdatedAt).Take(6)
            .Select(x => new ActivityItem { Id = x.Id, Controller = "Episodes", Type = "Episode", Icon = "bi-play-btn", Title = x.Title, Status = x.Status, UpdatedAt = x.UpdatedAt })
            .ToListAsync());
        recent.AddRange(await Db.Topics.AsNoTracking().OrderByDescending(x => x.UpdatedAt).Take(6)
            .Select(x => new ActivityItem { Id = x.Id, Controller = "Topics", Type = "Topic", Icon = "bi-journal-text", Title = x.Title, Status = x.Status, UpdatedAt = x.UpdatedAt })
            .ToListAsync());
        recent.AddRange(await Db.Regions.AsNoTracking().OrderByDescending(x => x.UpdatedAt).Take(6)
            .Select(x => new ActivityItem { Id = x.Id, Controller = "Regions", Type = "Region", Icon = "bi-globe-americas", Title = x.Name, Status = x.Status, UpdatedAt = x.UpdatedAt })
            .ToListAsync());
        recent.AddRange(await Db.Events.AsNoTracking().OrderByDescending(x => x.UpdatedAt).Take(6)
            .Select(x => new ActivityItem { Id = x.Id, Controller = "Events", Type = "Event", Icon = "bi-calendar-event", Title = x.Title, Status = x.Status, UpdatedAt = x.UpdatedAt })
            .ToListAsync());

        var latest = recent.OrderByDescending(x => x.UpdatedAt).Take(10).ToList();
        foreach (var item in latest) item.EditUrl = Url.Action("Edit", item.Controller, new { id = item.Id })!;

        var now = DateTime.UtcNow;
        var mainTypes = breakdown.Where(x => x.Label != "Episodes").ToList();
        return View(new DashboardViewModel
        {
            Programs = breakdown[0].Total,
            Episodes = breakdown[1].Total,
            Topics = breakdown[2].Total,
            Regions = breakdown[3].Total,
            Events = breakdown[4].Total,
            Published = mainTypes.Sum(x => x.Published),
            Drafts = mainTypes.Sum(x => x.Draft),
            Archived = mainTypes.Sum(x => x.Archived),
            UnreadMessages = await Db.ContactMessages.CountAsync(x => !x.IsRead),
            Breakdown = breakdown,
            Recent = latest,
            UpcomingEvents = await Db.Events.AsNoTracking()
                .Where(x => (x.EndAt ?? x.StartAt) >= now)
                .OrderBy(x => x.StartAt)
                .Take(4)
                .ToListAsync()
        });
    }
}
