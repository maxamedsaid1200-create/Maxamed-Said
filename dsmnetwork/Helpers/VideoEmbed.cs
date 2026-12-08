using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace Dsmnetwork.Helpers;

/// <summary>
/// Turns YouTube and Vimeo page links into embeddable player URLs. Any other address is not
/// embedded (the episode page shows an external "watch" link instead), which keeps iframes
/// limited to trusted video hosts.
/// </summary>
public static partial class VideoEmbed
{
    public static string? ToEmbedUrl(string? url)
    {
        var youTubeId = GetYouTubeId(url);
        if (youTubeId is not null) return $"https://www.youtube-nocookie.com/embed/{youTubeId}?rel=0";

        var vimeoId = GetVimeoId(url);
        return vimeoId is not null ? $"https://player.vimeo.com/video/{vimeoId}" : null;
    }

    public static string? GetThumbnailUrl(string? url)
    {
        var youTubeId = GetYouTubeId(url);
        return youTubeId is null ? null : $"https://i.ytimg.com/vi/{youTubeId}/hqdefault.jpg";
    }

    public static bool IsSupported(string? url) => ToEmbedUrl(url) is not null;

    private static string? GetYouTubeId(string? url)
    {
        if (!TryParse(url, out var host, out var segments, out var uri)) return null;

        string? id = null;
        if (host is "youtube.com" or "youtube-nocookie.com" or "music.youtube.com")
        {
            if (segments is ["watch"])
                id = QueryHelpers.ParseQuery(uri.Query).TryGetValue("v", out var v) ? v.ToString() : null;
            else if (segments.Length >= 2 && (segments[0] is "embed" or "shorts" or "live" or "v"))
                id = segments[1];
        }
        else if (host == "youtu.be" && segments.Length >= 1)
        {
            id = segments[0];
        }

        return id is not null && YouTubeId().IsMatch(id) ? id : null;
    }

    private static string? GetVimeoId(string? url)
    {
        if (!TryParse(url, out var host, out var segments, out _)) return null;
        if (host == "vimeo.com" && segments.Length >= 1 && segments[^1].All(char.IsDigit)) return segments[^1];
        if (host == "player.vimeo.com" && segments is ["video", var id] && id.All(char.IsDigit)) return id;
        return null;
    }

    private static bool TryParse(string? url, out string host, out string[] segments, [NotNullWhen(true)] out Uri? uri)
    {
        host = string.Empty;
        segments = [];
        uri = null;
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp))
        {
            return false;
        }

        uri = parsed;
        host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host[4..];
        else if (host.StartsWith("m.")) host = host[2..];
        segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return true;
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{6,20}$")]
    private static partial Regex YouTubeId();
}
