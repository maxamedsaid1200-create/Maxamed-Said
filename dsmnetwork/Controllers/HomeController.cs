using System.Diagnostics;
using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers;

public class HomeController(ApplicationDbContext db) : SiteControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var now = DateTime.UtcNow;

        // Featured block: the newest featured topics, program and event, mixed together.
        var featured = new List<ContentCard>();
        featured.AddRange(await db.Topics.AsNoTracking().WhereLive().Where(x => x.IsFeatured)
            .OrderByDescending(x => x.PublishedAt).Take(2)
            .Select(x => new ContentCard
            {
                Type = "Topic", Title = x.Title, Slug = x.Slug, Summary = x.ShortDescription, ImageUrl = x.ImageUrl,
                Category = x.Category != null ? x.Category.Name : "Topic", Date = x.PublishedAt
            }).ToListAsync());
        featured.AddRange(await db.Programs.AsNoTracking().WhereLive().Where(x => x.IsFeatured)
            .OrderByDescending(x => x.PublishedAt).Take(1)
            .Select(x => new ContentCard
            {
                Type = "Program", Title = x.Title, Slug = x.Slug, Summary = x.ShortDescription, ImageUrl = x.ImageUrl,
                Category = x.Category != null ? x.Category.Name : "Program", Date = x.PublishedAt
            }).ToListAsync());
        featured.AddRange(await db.Events.AsNoTracking().WhereLive().Where(x => x.IsFeatured && (x.EndAt ?? x.StartAt) >= now)
            .OrderBy(x => x.StartAt).Take(1)
            .Select(x => new ContentCard
            {
                Type = "Event", Title = x.Title, Slug = x.Slug, Summary = x.ShortDescription, ImageUrl = x.ImageUrl,
                Category = x.Category != null ? x.Category.Name : "Event", Date = x.StartAt
            }).ToListAsync());
        foreach (var card in featured) card.Url = CardUrl(card);

        var featuredTopicSlugs = featured.Where(x => x.Type == "Topic").Select(x => x.Slug).ToList();

        var model = new HomeViewModel
        {
            Featured = featured,
            LatestPrograms = await db.Programs.AsNoTracking()
                .Include(x => x.Category)
                .Include(x => x.Episodes.Where(e => e.Status == ContentStatus.Published && e.PublishedAt <= now))
                .WhereLive()
                .OrderByDescending(x => x.PublishedAt)
                .Take(3)
                .ToListAsync(),
            Topics = await db.Topics.AsNoTracking()
                .Include(x => x.Category)
                .Include(x => x.Author)
                .WhereLive()
                .Where(x => !featuredTopicSlugs.Contains(x.Slug))
                .OrderByDescending(x => x.IsFeatured)
                .ThenByDescending(x => x.PublishedAt)
                .Take(6)
                .ToListAsync(),
            Regions = await db.Regions.AsNoTracking()
                .WhereLive()
                .OrderByDescending(x => x.ProgramRegions.Count + x.TopicRegions.Count + x.EventRegions.Count)
                .ThenBy(x => x.Name)
                .Take(4)
                .ToListAsync(),
            UpcomingEvents = await db.Events.AsNoTracking()
                .Include(x => x.Category)
                .WhereLive()
                .Where(x => (x.EndAt ?? x.StartAt) >= now)
                .OrderBy(x => x.StartAt)
                .Take(3)
                .ToListAsync(),
            Stats = await GetStatsAsync()
        };

        SetSeo("Ideas worth carrying forward",
            "DSMNETWORK brings together programs, analysis, regional perspectives and events that help people understand a changing world.");
        return View(model);
    }

    [HttpGet("about")]
    public async Task<IActionResult> About()
    {
        SetSeo("About DSMNETWORK", "Learn about DSMNETWORK's mission, editorial approach and the team behind the platform.");
        return View(new AboutViewModel
        {
            Stats = await GetStatsAsync(),
            Team = await db.Authors.AsNoTracking().OrderBy(x => x.Name).Take(8).ToListAsync()
        });
    }

    [HttpGet("contact")]
    public IActionResult Contact()
    {
        SetSeo("Nala soo xiriir", "La xiriir kooxda tifaftirka ee DSMNETWORK.");
        return View(new ContactViewModel());
    }

    [HttpPost("contact")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactViewModel model)
    {
        if (!ModelState.IsValid)
        {
            SetSeo("Nala soo xiriir", "La xiriir kooxda tifaftirka ee DSMNETWORK.");
            return View(model);
        }

        db.ContactMessages.Add(new ContactMessage
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Subject = model.Subject?.Trim(),
            Message = model.Message.Trim()
        });
        await db.SaveChangesAsync();

        TempData["Success"] = "Mahadsanid fariintaada. Kooxda DSMNETWORK waxay kuugu jawaabi doontaa dhawaan.";
        return RedirectToAction(nameof(Contact));
    }

    [HttpGet("privacy")]
    public IActionResult Privacy()
    {
        SetSeo("Privacy policy", "How DSMNETWORK handles the information you share with us.");
        return View();
    }

    [Route("error/{code:int}")]
    [IgnoreAntiforgeryToken]
    public IActionResult StatusCodePage(int code)
    {
        ViewData["Title"] = code == 404 ? "Page not found" : "Something went wrong";
        ViewData["NoIndex"] = true;
        return View("StatusCode", code);
    }

    [Route("error")]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["Title"] = "Something went wrong";
        ViewData["NoIndex"] = true;
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private async Task<SiteStats> GetStatsAsync() => new()
    {
        Programs = await db.Programs.WhereLive().CountAsync(),
        Episodes = await db.ProgramEpisodes.WhereLive().CountAsync(e => e.Program!.Status == ContentStatus.Published),
        Topics = await db.Topics.WhereLive().CountAsync(),
        Regions = await db.Regions.WhereLive().CountAsync(),
        Events = await db.Events.WhereLive().CountAsync()
    };
}
