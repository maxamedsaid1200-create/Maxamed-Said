using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Dsmnetwork.Data;
using Dsmnetwork.Models;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Services;

/// <summary>Shared content rules: slug generation/validation and region hierarchy lookups.</summary>
public partial class ContentService(ApplicationDbContext db)
{
    /// <summary>Slugs that would collide with fixed public routes such as /events/upcoming.</summary>
    private static readonly HashSet<string> ReservedSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        "category", "tag", "upcoming", "past", "episodes", "search", "new", "create", "edit", "admin"
    };

    public static string Slugify(string? value, int maxLength = 180)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var normalized = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : '-');
        }

        var slug = MultipleDashes().Replace(builder.ToString(), "-").Trim('-');
        if (slug.Length > maxLength) slug = slug[..maxLength].Trim('-');
        return slug;
    }

    /// <summary>
    /// Normalises the requested slug (or builds one from the fallback text) and returns an error
    /// message when it is empty, reserved or already used by another record of the same type.
    /// </summary>
    public async Task<(string Slug, string? Error)> PrepareSlugAsync<T>(
        IQueryable<T> set, string? requestedSlug, string fallbackText, int currentId)
        where T : class, ISlugEntity
    {
        var slug = Slugify(string.IsNullOrWhiteSpace(requestedSlug) ? fallbackText : requestedSlug);
        if (string.IsNullOrEmpty(slug))
            return (slug, "Enter a slug using letters or numbers.");
        if (ReservedSlugs.Contains(slug))
            return (slug, $"\"{slug}\" is reserved by the site. Choose a different slug.");
        if (await set.AnyAsync(x => x.Slug == slug && x.Id != currentId))
            return (slug, $"The slug \"{slug}\" is already in use. Choose a different one.");
        return (slug, null);
    }

    /// <summary>Returns the region id together with the ids of every nested sub-region.</summary>
    public async Task<List<int>> GetRegionTreeIdsAsync(int regionId)
    {
        var all = await db.Regions.AsNoTracking()
            .Select(x => new { x.Id, x.ParentRegionId })
            .ToListAsync();

        var result = new List<int> { regionId };
        var queue = new Queue<int>(result);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var child in all.Where(x => x.ParentRegionId == current && !result.Contains(x.Id)))
            {
                result.Add(child.Id);
                queue.Enqueue(child.Id);
            }
        }
        return result;
    }

    [GeneratedRegex("-+")]
    private static partial Regex MultipleDashes();
}
