using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class RegionsController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.Regions.AsNoTracking()
            .Include(x => x.ParentRegion)
            .Include(x => x.ProgramRegions)
            .Include(x => x.TopicRegions)
            .Include(x => x.EventRegions)
            .AsSplitQuery()
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Name, p, SearchPattern.Escape) || (x.Countries != null && EF.Functions.ILike(x.Countries, p, SearchPattern.Escape)));
        }
        if (filter.Status.HasValue) query = query.Where(x => x.Status == filter.Status);

        return View(new AdminListViewModel<Region>
        {
            Items = await query.OrderBy(x => x.Name).ToPagedResultAsync(filter.Page, PageSize),
            Filter = filter
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new RegionFormViewModel();
        await PopulateAsync(form);
        return View("Edit", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RegionFormViewModel form)
    {
        var slug = await ValidateAsync(form, 0);
        var imageUrl = await ResolveImageAsync(form, null);
        if (!ModelState.IsValid)
        {
            await PopulateAsync(form);
            return View("Edit", form);
        }

        var item = new Region { Slug = slug, ImageUrl = imageUrl };
        form.ApplyTo(item);
        Db.Regions.Add(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Name}” was created.");
        return RedirectToAction(nameof(Edit), new { id = item.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.Regions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        var form = RegionFormViewModel.FromEntity(item);
        await PopulateAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RegionFormViewModel form)
    {
        var item = await Db.Regions.FirstOrDefaultAsync(x => x.Id == id);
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
        await Db.SaveChangesAsync();

        Flash($"“{item.Name}” was saved.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, ContentStatus status, string? returnUrl)
    {
        var item = await Db.Regions.FindAsync(id);
        if (item is null) return NotFound();

        item.Status = status;
        await Db.SaveChangesAsync();

        Flash($"“{item.Name}” is now {status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToReturnUrl(returnUrl, nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await Db.Regions.Include(x => x.ChildRegions).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        // Sub-regions are kept and simply move up a level.
        foreach (var child in item.ChildRegions) child.ParentRegionId = item.ParentRegionId;
        Db.Regions.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Name}” was deleted. Content linked to it was kept.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> ValidateAsync(RegionFormViewModel form, int id)
    {
        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Regions, form.Slug, form.Name, id);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);

        if (form.ParentRegionId.HasValue)
        {
            if (!await Db.Regions.AnyAsync(x => x.Id == form.ParentRegionId))
                ModelState.AddModelError(nameof(form.ParentRegionId), "The selected parent region no longer exists.");
            else if (id > 0 && (await ContentRules.GetRegionTreeIdsAsync(id)).Contains(form.ParentRegionId.Value))
                ModelState.AddModelError(nameof(form.ParentRegionId), "A region cannot be placed inside itself or one of its sub-regions.");
        }
        return slug;
    }

    private async Task PopulateAsync(RegionFormViewModel form)
    {
        var excluded = form.Id > 0 ? await ContentRules.GetRegionTreeIdsAsync(form.Id) : new List<int>();
        form.ParentOptions = (await Db.Regions.AsNoTracking()
                .Where(x => !excluded.Contains(x.Id) && x.Type != RegionType.Country)
                .OrderBy(x => x.Name)
                .ToListAsync())
            .Select(x => new SelectListItem($"{x.Name} ({x.Type.GetDisplayName()})", x.Id.ToString()));
        form.ImageLibrary = Images.GetLibrary();
    }
}
