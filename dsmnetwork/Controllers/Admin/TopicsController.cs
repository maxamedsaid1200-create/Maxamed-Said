using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class TopicsController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.Topics.AsNoTracking().Include(x => x.Category).Include(x => x.Author).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Title, p, SearchPattern.Escape) || EF.Functions.ILike(x.Slug, p, SearchPattern.Escape));
        }
        if (filter.Status.HasValue) query = query.Where(x => x.Status == filter.Status);
        if (filter.CategoryId.HasValue) query = query.Where(x => x.CategoryId == filter.CategoryId);

        return View(new AdminListViewModel<Topic>
        {
            Items = await query.OrderByDescending(x => x.UpdatedAt).ToPagedResultAsync(filter.Page, PageSize),
            Filter = filter,
            CategoryOptions = await CategoryOptionsAsync(CategoryScope.Topics)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new TopicFormViewModel();
        await PopulateAsync(form);
        return View("Edit", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TopicFormViewModel form)
    {
        var slug = await ValidateAsync(form, 0);
        var imageUrl = await ResolveImageAsync(form, null);
        if (!ModelState.IsValid)
        {
            await PopulateAsync(form);
            return View("Edit", form);
        }

        var item = new Topic { Slug = slug, ImageUrl = imageUrl };
        form.ApplyTo(item);
        await SyncRelationsAsync(item, form);
        Db.Topics.Add(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was created as {item.Status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToAction(nameof(Edit), new { id = item.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.Topics.AsNoTracking()
            .Include(x => x.TopicRegions)
            .Include(x => x.TopicTags)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        var form = TopicFormViewModel.FromEntity(item);
        await PopulateAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TopicFormViewModel form)
    {
        var item = await Db.Topics
            .Include(x => x.TopicRegions)
            .Include(x => x.TopicTags)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id);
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
        await SyncRelationsAsync(item, form);
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was saved.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, ContentStatus status, string? returnUrl)
    {
        var item = await Db.Topics.FindAsync(id);
        if (item is null) return NotFound();

        item.Status = status;
        if (status == ContentStatus.Published && item.PublishedAt > DateTime.UtcNow) item.PublishedAt = FormDefaults.Now();
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” is now {status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToReturnUrl(returnUrl, nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await Db.Topics.FindAsync(id);
        if (item is null) return NotFound();

        Db.Topics.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"“{item.Title}” was deleted.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> ValidateAsync(TopicFormViewModel form, int id)
    {
        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Topics, form.Slug, form.Title, id);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);
        await ValidateReferencesAsync(form.CategoryId, form.AuthorId);
        return slug;
    }

    /// <summary>Updates regions and tags, creating any new tags typed as a comma-separated list.</summary>
    private async Task SyncRelationsAsync(Topic item, TopicFormViewModel form)
    {
        SyncJoin(item.TopicRegions, await ValidRegionIdsAsync(form.RegionIds), x => x.RegionId, rid => new TopicRegion { RegionId = rid });

        var requested = form.TagIds.Distinct().ToList();
        var tagIds = await Db.Tags.Where(x => requested.Contains(x.Id)).Select(x => x.Id).ToListAsync();

        var newNames = (form.NewTags ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.Length is > 0 and <= 80)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var name in newNames)
        {
            var slug = ContentService.Slugify(name, 100);
            if (string.IsNullOrEmpty(slug)) continue;

            var tag = await Db.Tags.FirstOrDefaultAsync(x => x.Slug == slug);
            if (tag is null)
            {
                tag = new Tag { Name = name, Slug = slug };
                Db.Tags.Add(tag);
                await Db.SaveChangesAsync();
            }
            tagIds.Add(tag.Id);
        }

        SyncJoin(item.TopicTags, tagIds.Distinct(), x => x.TagId, tid => new TopicTag { TagId = tid });
    }

    private async Task PopulateAsync(TopicFormViewModel form)
    {
        form.CategoryOptions = await CategoryOptionsAsync(CategoryScope.Topics);
        form.AuthorOptions = await AuthorOptionsAsync();
        form.RegionOptions = await RegionOptionsAsync();
        form.TagOptions = await Db.Tags.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        form.ImageLibrary = Images.GetLibrary();
    }
}
