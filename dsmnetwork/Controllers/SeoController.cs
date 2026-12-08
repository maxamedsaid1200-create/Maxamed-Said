using System.Security;
using System.Text;
using Dsmnetwork.Data;
using Dsmnetwork.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Controllers;

/// <summary>robots.txt and sitemap.xml, generated from published content.</summary>
public class SeoController(ApplicationDbContext db) : Controller
{
    [HttpGet("robots.txt")]
    [ResponseCache(Duration = 3600)]
    public ContentResult Robots()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var body = new StringBuilder()
            .AppendLine("User-agent: *")
            .AppendLine("Allow: /")
            .AppendLine("Disallow: /admin")
            .AppendLine("Disallow: /search")
            .AppendLine("Disallow: /account")
            .AppendLine($"Sitemap: {baseUrl}/sitemap.xml")
            .ToString();
        return Content(body, "text/plain", Encoding.UTF8);
    }

    [HttpGet("sitemap.xml")]
    [ResponseCache(Duration = 3600)]
    public async Task<ContentResult> Sitemap()
    {
        var entries = new List<(string Path, DateTime? Modified)>
        {
            ("/", null), ("/programs", null), ("/topics", null), ("/regions", null),
            ("/events", null), ("/events/upcoming", null), ("/events/past", null), ("/about", null), ("/contact", null)
        };

        entries.AddRange((await db.Programs.AsNoTracking().WhereLive().Select(x => new { x.Slug, x.UpdatedAt }).ToListAsync())
            .Select(x => ($"/programs/{x.Slug}", (DateTime?)x.UpdatedAt)));
        entries.AddRange((await db.ProgramEpisodes.AsNoTracking().WhereLive()
                .Where(x => x.Program!.Status == Models.ContentStatus.Published)
                .Select(x => new { x.Program!.Slug, x.EpisodeNumber, x.UpdatedAt }).ToListAsync())
            .Select(x => ($"/programs/{x.Slug}/episodes/{x.EpisodeNumber}", (DateTime?)x.UpdatedAt)));
        entries.AddRange((await db.Topics.AsNoTracking().WhereLive().Select(x => new { x.Slug, x.UpdatedAt }).ToListAsync())
            .Select(x => ($"/topics/{x.Slug}", (DateTime?)x.UpdatedAt)));
        entries.AddRange((await db.Regions.AsNoTracking().WhereLive().Select(x => new { x.Slug, x.UpdatedAt }).ToListAsync())
            .Select(x => ($"/regions/{x.Slug}", (DateTime?)x.UpdatedAt)));
        entries.AddRange((await db.Events.AsNoTracking().WhereLive().Select(x => new { x.Slug, x.UpdatedAt }).ToListAsync())
            .Select(x => ($"/events/{x.Slug}", (DateTime?)x.UpdatedAt)));

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var xml = new StringBuilder()
            .Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>")
            .Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
        foreach (var (path, modified) in entries)
        {
            xml.Append("<url><loc>").Append(SecurityElement.Escape(baseUrl + path)).Append("</loc>");
            if (modified.HasValue) xml.Append("<lastmod>").Append(modified.Value.ToString("yyyy-MM-dd")).Append("</lastmod>");
            xml.Append("</url>");
        }
        xml.Append("</urlset>");

        return Content(xml.ToString(), "application/xml", Encoding.UTF8);
    }
}
