using Dsmnetwork.Data;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

/// <summary>
/// Base class for every admin controller: restricted to the Administrator role and served from /admin.
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public abstract class AdminControllerBase(ApplicationDbContext db, ContentService contentRules, ImageService images) : Controller
{
    protected const int PageSize = 15;

    protected ApplicationDbContext Db { get; } = db;
    protected ContentService ContentRules { get; } = contentRules;
    protected ImageService Images { get; } = images;

    /// <summary>
    /// Keeps redirects inside the admin area. Programs, Topics, Regions and Events also have public controllers
    /// with an Index action, and without an explicit area routing would pick the public page.
    /// </summary>
    public override RedirectToActionResult RedirectToAction(string? actionName, string? controllerName, object? routeValues, string? fragment)
    {
        var values = new RouteValueDictionary(routeValues);
        if (!values.ContainsKey("area")) values["area"] = "Admin";
        return base.RedirectToAction(actionName, controllerName, values, fragment);
    }

    protected void Flash(string message, string type = "success")
    {
        TempData["FlashMessage"] = message;
        TempData["FlashType"] = type;
    }

    protected IActionResult RedirectToReturnUrl(string? returnUrl, string fallbackAction, object? routeValues = null) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(fallbackAction, routeValues);

    protected async Task<IEnumerable<SelectListItem>> CategoryOptionsAsync(CategoryScope scope) =>
        (await Db.Categories.AsNoTracking()
            .Where(x => x.Scope == CategoryScope.All || x.Scope == scope)
            .OrderBy(x => x.Name)
            .ToListAsync())
        .Select(x => new SelectListItem(x.Name, x.Id.ToString()));

    protected async Task<IEnumerable<SelectListItem>> AuthorOptionsAsync() =>
        (await Db.Authors.AsNoTracking().OrderBy(x => x.Name).ToListAsync())
        .Select(x => new SelectListItem(x.Name, x.Id.ToString()));

    protected async Task<IEnumerable<SelectListItem>> ProgramOptionsAsync() =>
        (await Db.Programs.AsNoTracking().OrderBy(x => x.Title).ToListAsync())
        .Select(x => new SelectListItem(x.Title, x.Id.ToString()));

    protected Task<List<Region>> RegionOptionsAsync() =>
        Db.Regions.AsNoTracking().OrderBy(x => x.Name).ToListAsync();

    /// <summary>Drops ids that do not exist so tampered form posts cannot break foreign keys.</summary>
    protected Task<List<int>> ValidRegionIdsAsync(IEnumerable<int> ids)
    {
        var requested = ids.Distinct().ToList();
        return Db.Regions.Where(x => requested.Contains(x.Id)).Select(x => x.Id).ToListAsync();
    }

    protected async Task ValidateReferencesAsync(int? categoryId, int? authorId = null)
    {
        if (categoryId.HasValue && !await Db.Categories.AnyAsync(x => x.Id == categoryId))
            ModelState.AddModelError("CategoryId", "The selected category no longer exists.");
        if (authorId.HasValue && !await Db.Authors.AnyAsync(x => x.Id == authorId))
            ModelState.AddModelError("AuthorId", "The selected author no longer exists.");
    }

    /// <summary>
    /// Applies the image choice made in the form (upload, library pick, keep or remove) and returns the
    /// resulting URL. Upload problems are reported through ModelState.
    /// </summary>
    protected async Task<string?> ResolveImageAsync(ImageFormModel form, string? currentUrl)
    {
        if (form.ImageFile is { Length: > 0 })
        {
            try
            {
                form.ImageUrl = await Images.SaveAsync(form.ImageFile);
                form.RemoveImage = false;
                return form.ImageUrl;
            }
            catch (ImageUploadException exception)
            {
                ModelState.AddModelError(nameof(form.ImageFile), exception.Message);
                form.ImageUrl = currentUrl;
                return currentUrl;
            }
        }

        if (form.RemoveImage)
        {
            form.ImageUrl = null;
            return null;
        }

        if (string.IsNullOrWhiteSpace(form.ImageUrl)) return null;
        if (form.ImageUrl == currentUrl || Images.IsLibraryImage(form.ImageUrl)) return form.ImageUrl;

        ModelState.AddModelError(nameof(form.ImageUrl), "Choose an image from the media library or upload a new one.");
        form.ImageUrl = currentUrl;
        return currentUrl;
    }

    /// <summary>Adds and removes join rows so a many-to-many collection matches the selected ids.</summary>
    protected static void SyncJoin<TJoin>(ICollection<TJoin> current, IEnumerable<int> selectedIds,
        Func<TJoin, int> key, Func<int, TJoin> create)
    {
        var selected = selectedIds.ToHashSet();
        foreach (var join in current.Where(x => !selected.Contains(key(x))).ToList()) current.Remove(join);
        foreach (var id in selected.Where(id => current.All(x => key(x) != id))) current.Add(create(id));
    }
}
