using System.Text;
using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers;

[Route("events")]
public class EventsController(ApplicationDbContext db) : SiteControllerBase
{
    private const int PageSize = 10;

    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1)
    {
        var now = DateTime.UtcNow;
        var farFuture = new DateTime(9999, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        // Upcoming events first (soonest first), then past events (most recent first).
        var query = Base()
            .OrderBy(x => (x.EndAt ?? x.StartAt) >= now ? 0 : 1)
            .ThenBy(x => (x.EndAt ?? x.StartAt) >= now ? x.StartAt : farFuture)
            .ThenByDescending(x => x.StartAt);

        SetSeo("Events", "Forums, workshops, screenings and conversations hosted by DSMNETWORK and its partners.");
        return View("Index", await BuildListAsync(query, page, "all", "Events",
            "Forums, workshops, screenings and public conversations — in person and online."));
    }

    [HttpGet("upcoming")]
    public async Task<IActionResult> Upcoming(int page = 1)
    {
        var now = DateTime.UtcNow;
        var query = Base().Where(x => (x.EndAt ?? x.StartAt) >= now).OrderBy(x => x.StartAt);

        SetSeo("Upcoming events", "Upcoming forums, workshops and screenings from DSMNETWORK.");
        return View("Index", await BuildListAsync(query, page, "upcoming", "Upcoming events",
            "Save the date. These gatherings are open for registration or coming soon."));
    }

    [HttpGet("past")]
    public async Task<IActionResult> Past(int page = 1)
    {
        var now = DateTime.UtcNow;
        var query = Base().Where(x => (x.EndAt ?? x.StartAt) < now).OrderByDescending(x => x.StartAt);

        SetSeo("Past events", "An archive of forums, workshops and screenings from DSMNETWORK.");
        return View("Index", await BuildListAsync(query, page, "past", "Past events",
            "An archive of conversations and gatherings we have hosted."));
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var item = await db.Events.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.EventRegions).ThenInclude(x => x.Region)
            .FirstOrDefaultAsync(x => x.Slug == slug);
        if (item is null || !CanView(item.Status, item.Status == ContentStatus.Published, "Events", item.Id)) return NotFound();

        var now = DateTime.UtcNow;
        var regionIds = item.EventRegions.Select(x => x.RegionId).ToList();
        var related = await Base()
            .Where(x => x.Id != item.Id && (x.EndAt ?? x.StartAt) >= now)
            .OrderByDescending(x => x.EventRegions.Any(r => regionIds.Contains(r.RegionId)))
            .ThenBy(x => x.StartAt)
            .Take(3)
            .ToListAsync();

        SetSeo(item.SeoTitle ?? item.Title, item.SeoDescription ?? item.ShortDescription, item.ImageUrl);
        return View(new EventDetailsViewModel { Event = item, Related = related });
    }

    /// <summary>Downloads the event as an .ics file so visitors can add it to their calendar.</summary>
    [HttpGet("{slug}/calendar.ics")]
    public async Task<IActionResult> Calendar(string slug)
    {
        var item = await Base().FirstOrDefaultAsync(x => x.Slug == slug);
        if (item is null) return NotFound();

        static string Escape(string? value) => (value ?? string.Empty)
            .Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", string.Empty).Replace("\n", "\\n");
        static string Stamp(DateTime value) => value.ToString("yyyyMMdd'T'HHmmss'Z'");

        var url = Url.Action(nameof(Details), "Events", new { slug }, Request.Scheme);
        var ics = new StringBuilder()
            .AppendLine("BEGIN:VCALENDAR")
            .AppendLine("VERSION:2.0")
            .AppendLine("PRODID:-//DSMNETWORK//Events//EN")
            .AppendLine("BEGIN:VEVENT")
            .AppendLine($"UID:event-{item.Id}@dsmnetwork")
            .AppendLine($"DTSTAMP:{Stamp(DateTime.UtcNow)}")
            .AppendLine($"DTSTART:{Stamp(item.StartAt)}")
            .AppendLine($"DTEND:{Stamp(item.EndAt ?? item.StartAt.AddHours(2))}")
            .AppendLine($"SUMMARY:{Escape(item.Title)}")
            .AppendLine($"DESCRIPTION:{Escape(item.ShortDescription + (url is null ? string.Empty : "\n" + url))}")
            .AppendLine($"LOCATION:{Escape(item.Location)}")
            .AppendLine("END:VEVENT")
            .AppendLine("END:VCALENDAR");

        return File(Encoding.UTF8.GetBytes(ics.ToString()), "text/calendar", $"{item.Slug}.ics");
    }

    private IQueryable<Event> Base() => db.Events.AsNoTracking().Include(x => x.Category).WhereLive();

    private async Task<EventListViewModel> BuildListAsync(IQueryable<Event> query, int page, string mode, string heading, string intro)
    {
        var now = DateTime.UtcNow;
        return new EventListViewModel
        {
            Events = await query.ToPagedResultAsync(page, PageSize),
            Mode = mode,
            Heading = heading,
            Intro = intro,
            UpcomingCount = await db.Events.WhereLive().CountAsync(x => (x.EndAt ?? x.StartAt) >= now),
            PastCount = await db.Events.WhereLive().CountAsync(x => (x.EndAt ?? x.StartAt) < now)
        };
    }
}
