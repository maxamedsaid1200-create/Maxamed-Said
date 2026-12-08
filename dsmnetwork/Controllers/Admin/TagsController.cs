using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class TagsController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.Tags.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Name, p, SearchPattern.Escape));
        }

        var rows = query.OrderBy(x => x.Name).Select(x => new TaxonomyRow
        {
            Id = x.Id,
            Name = x.Name,
            Slug = x.Slug,
            Usage = x.TopicTags.Count,
            UpdatedAt = x.UpdatedAt
        });

        return View(new AdminListViewModel<TaxonomyRow>
        {
            Items = await rows.ToPagedResultAsync(filter.Page, PageSize),
            Filter = filter,
            ShowStatusFilter = false
        });
    }

    [HttpGet]
    public IActionResult Create() => View("Edit", new TagFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TagFormViewModel form)
    {
        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Tags, form.Slug, form.Name, 0);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);
        if (!ModelState.IsValid) return View("Edit", form);

        var item = new Tag { Name = form.Name.Trim(), Slug = slug };
        Db.Tags.Add(item);
        await Db.SaveChangesAsync();

        Flash($"Tag “{item.Name}” was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.Tags.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        return View(new TagFormViewModel { Id = item.Id, Name = item.Name, Slug = item.Slug });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TagFormViewModel form)
    {
        var item = await Db.Tags.FindAsync(id);
        if (item is null) return NotFound();
        form.Id = id;

        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Tags, form.Slug, form.Name, id);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);
        if (!ModelState.IsValid) return View(form);

        item.Name = form.Name.Trim();
        item.Slug = slug;
        await Db.SaveChangesAsync();

        Flash($"Tag “{item.Name}” was saved.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await Db.Tags.FindAsync(id);
        if (item is null) return NotFound();

        Db.Tags.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"Tag “{item.Name}” was deleted and removed from its topics.");
        return RedirectToAction(nameof(Index));
    }
}
