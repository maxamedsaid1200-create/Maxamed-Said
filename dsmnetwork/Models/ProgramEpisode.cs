using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

public class ProgramEpisode : AuditableEntity, IPublishable
{
    public int ProgramId { get; set; }
    public MediaProgram? Program { get; set; }

    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 9999)]
    public int EpisodeNumber { get; set; } = 1;

    public string? Description { get; set; }

    [StringLength(500)]
    public string? ThumbnailUrl { get; set; }

    /// <summary>External video URL (YouTube or Vimeo). Videos are embedded, not hosted.</summary>
    [StringLength(500)]
    public string? VideoUrl { get; set; }

    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Human readable duration, e.g. "28 min".</summary>
    [StringLength(30)]
    public string? Duration { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Draft;
}
