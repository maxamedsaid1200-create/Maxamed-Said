using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Dsmnetwork.Models;

namespace Dsmnetwork.Helpers;

public enum EventTiming
{
    Upcoming,
    Live,
    Past
}

public static class DisplayExtensions
{
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }

    public static string CssClass(this ContentStatus status) => status switch
    {
        ContentStatus.Published => "status-published",
        ContentStatus.Draft => "status-draft",
        _ => "status-archived"
    };

    public static EventTiming GetTiming(this Event item)
    {
        var now = DateTime.UtcNow;
        if (now < item.StartAt) return EventTiming.Upcoming;
        return now <= item.EffectiveEnd ? EventTiming.Live : EventTiming.Past;
    }

    /// <summary>"Tue, 14 Jan 2027 · 18:00 – 20:00" style range for event pages.</summary>
    public static string FormatSchedule(this Event item)
    {
        var start = item.StartAt;
        if (item.EndAt is not { } end) return $"{start:ddd, d MMM yyyy} · {start:HH:mm}";
        return end.Date == start.Date
            ? $"{start:ddd, d MMM yyyy} · {start:HH:mm} – {end:HH:mm}"
            : $"{start:d MMM yyyy, HH:mm} – {end:d MMM yyyy, HH:mm}";
    }

    public static string GetInitials(this string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? "DSMNETWORK"
            : string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => char.ToUpperInvariant(part[0])));

    public static string ToRelativeTime(this DateTime utc)
    {
        var span = DateTime.UtcNow - utc;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays} d ago";
        return utc.ToString("d MMM yyyy");
    }
}
