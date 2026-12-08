using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

public class Event : AuditableEntity, ISlugEntity
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(220)]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string ShortDescription { get; set; } = string.Empty;

    public string? FullDescription { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    public DateTime StartAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndAt { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    [StringLength(60)]
    public string? EventType { get; set; }

    [StringLength(150)]
    public string? Organizer { get; set; }

    [StringLength(500)]
    public string? RegistrationUrl { get; set; }

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Draft;
    public bool IsFeatured { get; set; }

    [StringLength(160)]
    public string? SeoTitle { get; set; }

    [StringLength(320)]
    public string? SeoDescription { get; set; }

    public ICollection<EventRegion> EventRegions { get; set; } = new List<EventRegion>();

    /// <summary>The moment the event is considered over (end time, or start time when no end is set).</summary>
    public DateTime EffectiveEnd => EndAt ?? StartAt;
}
