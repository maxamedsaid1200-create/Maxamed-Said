namespace Dsmnetwork.Helpers;

/// <summary>
/// Builds patterns for PostgreSQL's case-insensitive ILIKE operator. PostgreSQL compares text case-sensitively,
/// so searches use <c>EF.Functions.ILike(column, SearchPattern.Contains(term), SearchPattern.Escape)</c>.
/// Wildcard characters typed by the user (% and _) are escaped so they are matched literally.
/// </summary>
public static class SearchPattern
{
    public const string Escape = "\\";

    public static string Contains(string term) =>
        "%" + term.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}
