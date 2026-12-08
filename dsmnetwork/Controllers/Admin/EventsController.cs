using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class EventsController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    private static readonly string[] DefaultEventTypes = ["Conference", "Forum", "Workshop", "Webinar", "Screening", "Meetup", "Roundtable"];

    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.Events.AsNoTracking().Include(x => x.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Title, p, SearchPattern.Escape) || (x.Location != null && EF.Functions.ILike(x.Location, p, SearchPattern.Escape)));
        }
        if (filter.Status.HasValue) query = query.Where(x => x.Status == filter.Status);
        if (filter.CategoryId.HasValue) query = query.Where(x => x.CategoryId == filter.CategoryId);

        return View(new AdminListViewModel<Event>
        {
            Items = await query.OrderByDescending(x => x.StartAt).ToPagedResultAsync(filter.Page, PageSize),
            Filter = filter,
            CategoryOptions = await CategoryOptionsAsync(CategoryScope.Events)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new EventFormViewModel();
        await PopulateAsync(form);
        return View("Edit", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventFormViewModel form)
    {
        var slug = await ValidateAsync(form, 0);
        var imageUrl = await ResolveImageAsync(form, null);
        if (!ModelState.IsValid)
        {
            await PopulateAsync(form);
            return View("Edit", form);
        }

        var item = new Event { Slug = slug, ImageUrl = imageUrl };
        form.ApplyTo(item);
        SyncJoin(item.EventRegions, await ValidRegionIdsAsync(form.RegionIds), x => x.RegionId, rid => new EventRegion { RegionId = rid });
        Db.Events.Add(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was created as {item.Status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToAction(nameof(Edit), new { id = item.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.Events.AsNoTracking().Include(x => x.EventRegions).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        var form = EventFormViewModel.FromEntity(item);
        await PopulateAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventFormViewModel form)
    {
        var item = await Db.Events.Include(x => x.EventRegions).FirstOrDefaultAsync(x => x.Id == id);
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
        SyncJoin(item.EventRegions, await ValidRegionIdsAsync(form.RegionIds), x => x.RegionId, rid => new EventRegion { RegionId = rid });
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was saved.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, ContentStatus status, string? returnUrl)
    {
        var item = await Db.Events.FindAsync(id);
        if (item is null) return NotFound();

        item.Status = status;
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” is now {status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToReturnUrl(returnUrl, nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await Db.Events.FindAsync(id);
        if (item is null) return NotFound();

        Db.Events.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was deleted.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> ValidateAsync(EventFormViewModel form, int id)
    {
        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Events, form.Slug, form.Title, id);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);
        await ValidateReferencesAsync(form.CategoryId);

        if (!string.IsNullOrWhiteSpace(form.RegistrationUrl) && !form.RegistrationUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(form.RegistrationUrl), "Use a secure https:// registration address.");
        return slug;
    }

    private async Task PopulateAsync(EventFormViewModel form)
    {
        form.CategoryOptions = await CategoryOptionsAsync(CategoryScope.Events);
        form.RegionOptions = await RegionOptionsAsync();
        form.ImageLibrary = Images.GetLibrary();

        var used = await Db.Events.AsNoTracking()
            .Where(x => x.EventType != null)
            .Select(x => x.EventType!)
            .Distinct()
            .ToListAsync();
        form.EventTypeSuggestions = DefaultEventTypes.Union(used, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
    }
}
