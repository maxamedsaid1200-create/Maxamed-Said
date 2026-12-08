using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

public class AuthorsController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter)
    {
        var query = Db.Authors.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Name, p, SearchPattern.Escape) || (x.Email != null && EF.Functions.ILike(x.Email, p, SearchPattern.Escape)));
        }

        var rows = query.OrderBy(x => x.Name).Select(x => new TaxonomyRow
        {
            Id = x.Id,
            Name = x.Name,
            Detail = x.JobTitle,
            Description = x.Email,
            ImageUrl = x.AvatarUrl,
            Usage = x.Programs.Count + x.Topics.Count,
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
    public IActionResult Create() => View("Edit", new AuthorFormViewModel { ImageLibrary = Images.GetLibrary() });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AuthorFormViewModel form)
    {
        var avatar = await ResolveImageAsync(form, null);
        if (!ModelState.IsValid)
        {
            form.ImageLibrary = Images.GetLibrary();
            return View("Edit", form);
        }

        var item = new Author { AvatarUrl = avatar };
        Apply(form, item);
        Db.Authors.Add(item);
        await Db.SaveChangesAsync();

        Flash($"Author “{item.Name}” was created.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Db.Authors.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        return View(new AuthorFormViewModel
        {
            Id = item.Id,
            Name = item.Name,
            JobTitle = item.JobTitle,
            Bio = item.Bio,
            Email = item.Email,
            ImageUrl = item.AvatarUrl,
            ImageLibrary = Images.GetLibrary()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AuthorFormViewModel form)
    {
        var item = await Db.Authors.FindAsync(id);
        if (item is null) return NotFound();
        form.Id = id;

        var avatar = await ResolveImageAsync(form, item.AvatarUrl);
        if (!ModelState.IsValid)
        {
            form.ImageLibrary = Images.GetLibrary();
            return View(form);
        }

        Apply(form, item);
        item.AvatarUrl = avatar;
        await Db.SaveChangesAsync();

        Flash($"Author “{item.Name}” was saved.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await Db.Authors.FindAsync(id);
        if (item is null) return NotFound();

        Db.Authors.Remove(item);
        await Db.SaveChangesAsync();

        Flash($"Author “{item.Name}” was deleted. Their content was kept without a byline.");
        return RedirectToAction(nameof(Index));
    }

    private static void Apply(AuthorFormViewModel form, Author item)
    {
        item.Name = form.Name.Trim();
        item.JobTitle = form.JobTitle?.Trim();
        item.Bio = form.Bio?.Trim();
        item.Email = form.Email?.Trim();
    }
}
