using _255.Helpers;
using _255.Models;
using _255.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace _255.Controllers;

/// <summary>Shared helpers for the public website controllers.</summary>
public abstract class SiteControllerBase : Controller
{
    protected bool IsAdministrator => User.IsInRole(AppRoles.Administrator);

    /// <summary>
    /// Public visitors only see live content. Administrators may open unpublished content,
    /// which is then rendered in preview mode with a banner and a noindex tag.
    /// </summary>
    protected bool CanView(ContentStatus status, bool isLive, string adminController, int id)
    {
        if (isLive) return true;
        if (!IsAdministrator) return false;

        ViewData["PreviewStatus"] = status.GetDisplayName();
        ViewData["PreviewEditUrl"] = Url.Action("Edit", adminController, new { area = "Admin", id });
        ViewData["NoIndex"] = true;
        return true;
    }

    protected void SetSeo(string title, string? description = null, string? image = null, string type = "website")
    {
        ViewData["Title"] = title;
        if (!string.IsNullOrWhiteSpace(description)) ViewData["Description"] = TextFormatter.Truncate(description, 300);
        if (!string.IsNullOrWhiteSpace(image)) ViewData["OgImage"] = image;
        ViewData["OgType"] = type;
    }

    protected string CardUrl(ContentCard card) => card.Type switch
    {
        "Program" => Url.Action("Details", "Programs", new { slug = card.Slug })!,
        "Topic" => Url.Action("Details", "Topics", new { slug = card.Slug })!,
        "Event" => Url.Action("Details", "Events", new { slug = card.Slug })!,
        "Region" => Url.Action("Details", "Regions", new { slug = card.Slug })!,
        _ => Url.Action("Index", "Home")!
    };
}
