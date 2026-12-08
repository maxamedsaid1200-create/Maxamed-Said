using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

/// <summary>
/// A video/audio program (series). Named MediaProgram so it does not collide with the
/// application's own Program entry point; it is stored in the "Programs" table.
/// </summary>
public class MediaProgram : AuditableEntity, ISlugEntity, IPublishable
{
    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(400)]
    public string ShortDescription { get; set; } = string.Empty;

    public string? FullDescription { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public int? AuthorId { get; set; }
    public Author? Author { get; set; }

    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
    public ContentStatus Status { get; set; } = ContentStatus.Draft;
    public bool IsFeatured { get; set; }

    [StringLength(160)]
    public string? SeoTitle { get; set; }

    [StringLength(320)]
    public string? SeoDescription { get; set; }

    public ICollection<ProgramEpisode> Episodes { get; set; } = new List<ProgramEpisode>();
    public ICollection<ProgramRegion> ProgramRegions { get; set; } = new List<ProgramRegion>();
}
