using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace Dsmnetwork.Helpers;

/// <summary>
/// Converts the plain-text editor format into safe HTML. All text is HTML-encoded first, so raw
/// HTML typed into the admin is never rendered. Supported syntax:
///   blank line = new paragraph, "## " / "### " headings, "- " bullet lists, "1. " numbered lists,
///   "> " quotes, **bold**, *italic*, [link text](https://example.com).
/// </summary>
public static partial class TextFormatter
{
    public static IHtmlContent ToHtml(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return HtmlString.Empty;

        var html = new StringBuilder();
        foreach (var block in BlockSeparator().Split(text.Replace("\r\n", "\n").Trim()))
        {
            var lines = block.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            if (lines.Count == 0) continue;

            if (lines[0].StartsWith("### "))
            {
                html.Append("<h3>").Append(Inline(lines[0][4..])).Append("</h3>");
                lines.RemoveAt(0);
            }
            else if (lines[0].StartsWith("## "))
            {
                html.Append("<h2>").Append(Inline(lines[0][3..])).Append("</h2>");
                lines.RemoveAt(0);
            }

            if (lines.Count == 0) continue;

            if (lines.All(l => l.StartsWith("- ") || l.StartsWith("* ")))
            {
                html.Append("<ul>");
                foreach (var line in lines) html.Append("<li>").Append(Inline(line[2..])).Append("</li>");
                html.Append("</ul>");
            }
            else if (lines.All(l => OrderedItem().IsMatch(l)))
            {
                html.Append("<ol>");
                foreach (var line in lines) html.Append("<li>").Append(Inline(OrderedItem().Replace(line, string.Empty))).Append("</li>");
                html.Append("</ol>");
            }
            else if (lines.All(l => l.StartsWith('>')))
            {
                html.Append("<blockquote><p>")
                    .Append(string.Join("<br>", lines.Select(l => Inline(l.TrimStart('>', ' ')))))
                    .Append("</p></blockquote>");
            }
            else
            {
                html.Append("<p>").Append(string.Join("<br>", lines.Select(Inline))).Append("</p>");
            }
        }

        return new HtmlString(html.ToString());
    }

    /// <summary>Strips formatting markers to produce plain text (for excerpts, meta tags and reading time).</summary>
    public static string ToPlainText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var plain = Link().Replace(text, "$1");
        plain = MarkupChars().Replace(plain, string.Empty);
        return Whitespace().Replace(plain, " ").Trim();
    }

    public static int ReadingMinutes(string? text)
    {
        var words = ToPlainText(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Max(1, (int)Math.Ceiling(words / 220d));
    }

    public static string Truncate(string? text, int maxLength)
    {
        var plain = ToPlainText(text);
        if (plain.Length <= maxLength) return plain;
        var cut = plain[..maxLength];
        var lastSpace = cut.LastIndexOf(' ');
        return (lastSpace > maxLength / 2 ? cut[..lastSpace] : cut).TrimEnd('.', ',', ';', ':') + "…";
    }

    private static string Inline(string text)
    {
        var encoded = HtmlEncoder.Default.Encode(text);
        encoded = Link().Replace(encoded, m =>
            $"<a href=\"{m.Groups[2].Value}\" target=\"_blank\" rel=\"noopener noreferrer\">{m.Groups[1].Value}</a>");
        encoded = Bold().Replace(encoded, "<strong>$1</strong>");
        encoded = Italic().Replace(encoded, "<em>$1</em>");
        return encoded;
    }

    [GeneratedRegex(@"\n\s*\n")] private static partial Regex BlockSeparator();
    [GeneratedRegex(@"^\d+\.\s+")] private static partial Regex OrderedItem();
    [GeneratedRegex(@"\[([^\]]+)\]\((https?://[^\s)]+)\)")] private static partial Regex Link();
    [GeneratedRegex(@"\*\*(.+?)\*\*")] private static partial Regex Bold();
    [GeneratedRegex(@"\*([^*\s][^*]*?)\*")] private static partial Regex Italic();
    [GeneratedRegex(@"(^|\n)\s*(#{2,3}\s|[-*]\s|>\s?|\d+\.\s)|\*\*|\*")] private static partial Regex MarkupChars();
    [GeneratedRegex(@"\s+")] private static partial Regex Whitespace();
}
