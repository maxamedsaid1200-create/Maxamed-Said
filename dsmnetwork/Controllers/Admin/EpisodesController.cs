using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class EpisodesController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.ProgramEpisodes.AsNoTracking().Include(x => x.Program).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Title, p, SearchPattern.Escape));
        }
        if (filter.Status.HasValue) query = query.Where(x => x.Status == filter.Status);
        if (filter.ProgramId.HasValue) query = query.Where(x => x.ProgramId == filter.ProgramId);

        var ordered = filter.ProgramId.HasValue
            ? query.OrderBy(x => x.EpisodeNumber)
            : query.OrderByDescending(x => x.UpdatedAt);

        return View(new AdminListViewModel<ProgramEpisode>
        {
            Items = await ordered.ToPagedResultAsync(filter.Page, PageSize),
            Filter = filter,
            ProgramOptions = await ProgramOptionsAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? programId)
    {
        var form = new EpisodeFormViewModel();
        if (programId.HasValue && await Db.Programs.AnyAsync(x => x.Id == programId))
        {
            form.ProgramId = programId.Value;
            form.EpisodeNumber = (await Db.ProgramEpisodes.Where(x => x.ProgramId == programId)
                .MaxAsync(x => (int?)x.EpisodeNumber) ?? 0) + 1;
        }

        await PopulateAsync(form);
        return View("Edit", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EpisodeFormViewModel form)
    {
        await ValidateAsync(form, 0);
        var imageUrl = await ResolveImageAsync(form, null);
        if (!ModelState.IsValid)
        {
            await PopulateAsync(form);
            return View("Edit", form);
        }

        var item = new ProgramEpisode { ThumbnailUrl = imageUrl };
        form.ApplyTo(item);
        Db.ProgramEpisodes.Add(item);
        await Db.SaveChangesAsync();

        Flash($"Episode {item.EpisodeNumber} “{item.Title}” was created.");
        return RedirectToAction(nameof(Edit), new { id = item.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.ProgramEpisodes.AsNoTracking().Include(x => x.Program).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        var form = EpisodeFormViewModel.FromEntity(item);
        await PopulateAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EpisodeFormViewModel form)
    {
        var item = await Db.ProgramEpisodes.FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        form.Id = id;

        await ValidateAsync(form, id);
        var imageUrl = await ResolveImageAsync(form, item.ThumbnailUrl);
        if (!ModelState.IsValid)
        {
            await PopulateAsync(form);
            return View(form);
        }

        form.ApplyTo(item);
        item.ThumbnailUrl = imageUrl;
        await Db.SaveChangesAsync();

        Flash($"Episode {item.EpisodeNumber} “{item.Title}” was saved.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, ContentStatus status, string? returnUrl)
    {
        var item = await Db.ProgramEpisodes.FindAsync(id);
        if (item is null) return NotFound();

        item.Status = status;
        if (status == ContentStatus.Published && item.PublishedAt > DateTime.UtcNow) item.PublishedAt = FormDefaults.Now();
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” is now {status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToReturnUrl(returnUrl, nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var item = await Db.ProgramEpisodes.FindAsync(id);
        if (item is null) return NotFound();

        Db.ProgramEpisodes.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"Episode “{item.Title}” was deleted.");
        return RedirectToReturnUrl(returnUrl, nameof(Index), new { programId = item.ProgramId });
    }

    private async Task ValidateAsync(EpisodeFormViewModel form, int id)
    {
        if (form.ProgramId > 0 && !await Db.Programs.AnyAsync(x => x.Id == form.ProgramId))
            ModelState.AddModelError(nameof(form.ProgramId), "The selected program no longer exists.");

        if (await Db.ProgramEpisodes.AnyAsync(x => x.ProgramId == form.ProgramId && x.EpisodeNumber == form.EpisodeNumber && x.Id != id))
            ModelState.AddModelError(nameof(form.EpisodeNumber), "This program already has an episode with that number.");

        if (!string.IsNullOrWhiteSpace(form.VideoUrl) && !form.VideoUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(form.VideoUrl), "Use a secure https:// video address.");
    }

    private async Task PopulateAsync(EpisodeFormViewModel form)
    {
        form.ProgramOptions = await ProgramOptionsAsync();
        form.ImageLibrary = Images.GetLibrary();
        if (form.ProgramId > 0)
            form.ProgramSlug = await Db.Programs.Where(x => x.Id == form.ProgramId).Select(x => x.Slug).FirstOrDefaultAsync();
    }
}
