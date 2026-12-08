using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class CategoriesController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.Categories.AsNoTracking().AsQueryable();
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
            Scope = x.Scope,
            Description = x.Description,
            Usage = x.Programs.Count + x.Topics.Count + x.Events.Count,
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
    public IActionResult Create() => View("Edit", new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel form)
    {
        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Categories, form.Slug, form.Name, 0);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);
        if (!ModelState.IsValid) return View("Edit", form);

        var item = new Category { Name = form.Name.Trim(), Slug = slug, Scope = form.Scope, Description = form.Description?.Trim() };
        Db.Categories.Add(item);
        await Db.SaveChangesAsync();

        Flash($"Category “{item.Name}” was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        return View(new CategoryFormViewModel { Id = item.Id, Name = item.Name, Slug = item.Slug, Scope = item.Scope, Description = item.Description });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel form)
    {
        var item = await Db.Categories.FindAsync(id);
        if (item is null) return NotFound();
        form.Id = id;

        var (slug, error) = await ContentRules.PrepareSlugAsync(Db.Categories, form.Slug, form.Name, id);
        if (error is not null) ModelState.AddModelError(nameof(form.Slug), error);
        if (!ModelState.IsValid) return View(form);

        item.Name = form.Name.Trim();
        item.Slug = slug;
        item.Scope = form.Scope;
        item.Description = form.Description?.Trim();
        await Db.SaveChangesAsync();

        Flash($"Category “{item.Name}” was saved.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await Db.Categories.FindAsync(id);
        if (item is null) return NotFound();

        Db.Categories.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"Category “{item.Name}” was deleted. Its content is now uncategorised.");
        return RedirectToAction(nameof(Index));
    }
}
