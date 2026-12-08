using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers.Admin;

/// <summary>Inbox for messages sent through the public contact form.</summary>
public class MessagesController(ApplicationDbContext db, ContentService contentRules, ImageService images)
    : AdminControllerBase(db, contentRules, images)
{
    public async Task<IActionResult> Index([FromQuery] AdminListFilter filter, bool unread = false)
    {
        var query = Db.ContactMessages.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var p = SearchPattern.Contains(filter.Q);
            query = query.Where(x => EF.Functions.ILike(x.Name, p, SearchPattern.Escape) || EF.Functions.ILike(x.Email, p, SearchPattern.Escape)
                || (x.Subject != null && EF.Functions.ILike(x.Subject, p, SearchPattern.Escape)));
        }
        if (unread) query = query.Where(x => !x.IsRead);

        ViewBag.UnreadOnly = unread;
        return View(new AdminListViewModel<ContactMessage>
        {
            Items = await query.OrderByDescending(x => x.CreatedAt).ToPagedResultAsync(filter.Page, PageSize),
            Filter = filter,
            ShowStatusFilter = false
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await Db.ContactMessages.FindAsync(id);
        if (item is null) return NotFound();

        if (!item.IsRead)
        {
            item.IsRead = true;
            await Db.SaveChangesAsync();
        }
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkUnread(int id)
    {
        var item = await Db.ContactMessages.FindAsync(id);
        if (item is null) return NotFound();

        item.IsRead = false;
        await Db.SaveChangesAsync();
        Flash("Message marked as unread.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await Db.ContactMessages.FindAsync(id);
        if (item is null) return NotFound();

        Db.ContactMessages.Remove(item);
        await Db.SaveChangesAsync();
        Flash("Message deleted.");
        return RedirectToAction(nameof(Index));
    }
}
