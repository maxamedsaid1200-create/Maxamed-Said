using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class ProgramsController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.Programs.AsNoTracking().Include(x => x.Category).Include(x => x.Episodes).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Title, p, SearchPattern.Escape) || EF.Functions.ILike(x.Slug, p, SearchPattern.Escape));
        }
        if (filter.Status.HasValue) query = query.Where(x => x.Status == filter.Status);
        if (filter.CategoryId.HasValue) query = query.Where(x => x.CategoryId == filter.CategoryId);

        return View(new AdminListViewModel<MediaProgram>
        {
            Items = await query.OrderByDescending(x => x.UpdatedAt).ToPagedResultAsync(filter.Page, PageSize),
            Filter = filter,
            CategoryOptions = await CategoryOptionsAsync(CategoryScope.Programs)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new ProgramFormViewModel();
        await PopulateAsync(form);
        return View("Edit", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProgramFormViewModel form)
    {
        var slug = await ValidateAsync(form, 0);
        var imageUrl = await ResolveImageAsync(form, null);
        if (!ModelState.IsValid)
        {
            await PopulateAsync(form);
            return View("Edit", form);
        }

        var item = new MediaProgram { Slug = slug, ImageUrl = imageUrl };
        form.ApplyTo(item);
        SyncJoin(item.ProgramRegions, await ValidRegionIdsAsync(form.RegionIds), x => x.RegionId, id => new ProgramRegion { RegionId = id });
        Db.Programs.Add(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was created as {item.Status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToAction(nameof(Edit), new { id = item.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.Programs.AsNoTracking().Include(x => x.ProgramRegions).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        var form = ProgramFormViewModel.FromEntity(item);
        await PopulateAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProgramFormViewModel form)
    {
        var item = await Db.Programs.Include(x => x.ProgramRegions).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        form.Id = id;

        var slug = await ValidateAsync(form, id);
        var imageUrl = await ResolveImageAsync(form, item.ImageUrl);
        if (!ModelState.IsValid)
        {
            await PopulateAsync(form);
            return View(form);
        }

        form.ApplyTo(item);
        item.Slug = slug;
        item.ImageUrl = imageUrl;
        SyncJoin(item.ProgramRegions, await ValidRegionIdsAsync(form.RegionIds), x => x.RegionId, rid => new ProgramRegion { RegionId = rid });
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was saved.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, ContentStatus status, string? returnUrl)
    {
        var item = await Db.Programs.FindAsync(id);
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
        var item = await Db.Programs.FindAsync(id);
        if (item is null) return NotFound();

        Db.Programs.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” and its episodes were deleted.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> ValidateAsync(ProgramFormViewModel form, int id)
    {
        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Programs, form.Slug, form.Title, id);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);
        await ValidateReferencesAsync(form.CategoryId, form.AuthorId);
        return slug;
    }

    private async Task PopulateAsync(ProgramFormViewModel form)
    {
        form.CategoryOptions = await CategoryOptionsAsync(CategoryScope.Programs);
        form.AuthorOptions = await AuthorOptionsAsync();
        form.RegionOptions = await RegionOptionsAsync();
        form.ImageLibrary = Images.GetLibrary();
        if (form.Id > 0)
        {
            form.Slug ??= await Db.Programs.Where(x => x.Id == form.Id).Select(x => x.Slug).FirstOrDefaultAsync();
            form.Episodes = await Db.ProgramEpisodes.AsNoTracking()
                .Where(x => x.ProgramId == form.Id)
                .OrderBy(x => x.EpisodeNumber)
                .ToListAsync();
        }
    }
}
