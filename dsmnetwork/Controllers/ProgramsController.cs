using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers;

[Route("programs")]
public class ProgramsController(ApplicationDbContext db) : SiteControllerBase
{
    private const int PageSize = 9;

    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1)
    {
        SetSeo("Programs", "Original video series, interviews and documentaries from DSMNETWORK.");
        return View("Index", await BuildListAsync(null, page));
    }

    [HttpGet("category/{slug}")]
    public async Task<IActionResult> Category(string slug, int page = 1)
    {
        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug);
        if (category is null) return NotFound();

        SetSeo($"{category.Name} programs", category.Description ?? $"Programs in {category.Name} from DSMNETWORK.");
        return View("Index", await BuildListAsync(category, page));
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var program = await db.Programs.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Author)
            .Include(x => x.ProgramRegions).ThenInclude(x => x.Region)
            .FirstOrDefaultAsync(x => x.Slug == slug);
        if (program is null || !CanView(program.Status, program.IsLive(), "Programs", program.Id)) return NotFound();

        var episodes = db.ProgramEpisodes.AsNoTracking().Where(x => x.ProgramId == program.Id);
        if (!IsAdministrator) episodes = episodes.WhereLive();

        var now = DateTime.UtcNow;
        var related = await db.Programs.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Episodes.Where(e => e.Status == ContentStatus.Published && e.PublishedAt <= now))
            .WhereLive()
            .Where(x => x.Id != program.Id)
            .OrderByDescending(x => x.CategoryId == program.CategoryId)
            .ThenByDescending(x => x.PublishedAt)
            .Take(3)
            .ToListAsync();

        SetSeo(program.SeoTitle ?? program.Title, program.SeoDescription ?? program.ShortDescription, program.ImageUrl, "video.tv_show");
        return View(new ProgramDetailsViewModel
        {
            Program = program,
            Episodes = await episodes.OrderBy(x => x.EpisodeNumber).ToListAsync(),
            Related = related
        });
    }

    [HttpGet("{slug}/episodes")]
    public async Task<IActionResult> Episodes(string slug)
    {
        var program = await db.Programs.AsNoTracking().Include(x => x.Category).FirstOrDefaultAsync(x => x.Slug == slug);
        if (program is null || !CanView(program.Status, program.IsLive(), "Programs", program.Id)) return NotFound();

        var episodes = db.ProgramEpisodes.AsNoTracking().Where(x => x.ProgramId == program.Id);
        if (!IsAdministrator) episodes = episodes.WhereLive();

        SetSeo($"{program.Title}: all episodes", program.ShortDescription, program.ImageUrl);
        return View(new ProgramDetailsViewModel
        {
            Program = program,
            Episodes = await episodes.OrderBy(x => x.EpisodeNumber).ToListAsync()
        });
    }

    [HttpGet("{slug}/episodes/{number:int}")]
    public async Task<IActionResult> Episode(string slug, int number)
    {
        var program = await db.Programs.AsNoTracking().Include(x => x.Category).FirstOrDefaultAsync(x => x.Slug == slug);
        if (program is null) return NotFound();

        var episode = await db.ProgramEpisodes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProgramId == program.Id && x.EpisodeNumber == number);
        if (episode is null) return NotFound();

        var isLive = program.IsLive() && episode.IsLive();
        var status = program.IsLive() ? episode.Status : program.Status;
        if (!CanView(status, isLive, program.IsLive() ? "Episodes" : "Programs", program.IsLive() ? episode.Id : program.Id))
            return NotFound();

        var siblings = db.ProgramEpisodes.AsNoTracking().Where(x => x.ProgramId == program.Id && x.Id != episode.Id);
        if (!IsAdministrator) siblings = siblings.WhereLive();

        SetSeo($"{episode.Title} · {program.Title}", episode.Description ?? program.ShortDescription,
            episode.ThumbnailUrl ?? program.ImageUrl, "video.episode");
        return View(new EpisodeDetailsViewModel
        {
            Episode = episode,
            Program = program,
            Previous = await siblings.Where(x => x.EpisodeNumber < number).OrderByDescending(x => x.EpisodeNumber).FirstOrDefaultAsync(),
            Next = await siblings.Where(x => x.EpisodeNumber > number).OrderBy(x => x.EpisodeNumber).FirstOrDefaultAsync(),
            MoreEpisodes = await siblings.OrderBy(x => x.EpisodeNumber).Take(6).ToListAsync()
        });
    }

    private async Task<ProgramListViewModel> BuildListAsync(Category? category, int page)
    {
        var now = DateTime.UtcNow;
        IQueryable<MediaProgram> query = db.Programs.AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Episodes.Where(e => e.Status == ContentStatus.Published && e.PublishedAt <= now))
            .WhereLive();
        if (category is not null) query = query.Where(x => x.CategoryId == category.Id);

        return new ProgramListViewModel
        {
            Programs = await query.OrderByDescending(x => x.IsFeatured).ThenByDescending(x => x.PublishedAt).ToPagedResultAsync(page, PageSize),
            ActiveCategory = category,
            Categories = await db.Categories.AsNoTracking()
                .Where(c => c.Programs.Any(p => p.Status == ContentStatus.Published && p.PublishedAt <= now))
                .OrderBy(c => c.Name)
                .ToListAsync()
        };
    }
}
