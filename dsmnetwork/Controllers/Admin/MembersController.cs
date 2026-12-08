using Dsmnetwork.Data;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Dsmnetwork.Controllers.Admin;

/// <summary>Visitors who created an account on the public website.</summary>
public class MembersController(
    ApplicationDbContext db, ContentService contentRules, ImageService images, UserManager<ApplicationUser> userManager)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index(string? q)
    {
        var members = (await userManager.GetUsersInRoleAsync(AppRoles.Member)).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(q))
            members = members.Where(x => (x.DisplayName ?? string.Empty).Contains(q, StringComparison.OrdinalIgnoreCase)
                                         || (x.Email ?? string.Empty).Contains(q, StringComparison.OrdinalIgnoreCase));

        ViewBag.Query = q;
        return View(members.OrderBy(x => x.DisplayName ?? x.Email).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        // Administrators can never be removed from this page.
        if (!await userManager.IsInRoleAsync(user, AppRoles.Member) || await userManager.IsInRoleAsync(user, AppRoles.Administrator))
        {
            Flash("That account cannot be deleted here.", "danger");
            return RedirectToAction(nameof(Index));
        }

        await userManager.DeleteAsync(user);
        Flash($"The account of {user.DisplayName ?? user.Email} was deleted.");
        return RedirectToAction(nameof(Index));
    }
}
