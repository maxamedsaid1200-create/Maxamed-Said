using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

/// <summary>Articles, reports, research and other editorial content.</summary>
public class Topic : AuditableEntity, ISlugEntity, IPublishable
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(220)]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>
    /// Body text. Supports a small, safe formatting syntax: blank lines separate paragraphs,
    /// "## " / "### " headings, "- " lists, "> " quotes, **bold**, *italic* and [links](https://...).
    /// </summary>
    [Required]
    public string Content { get; set; } = string.Empty;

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

    public ICollection<TopicTag> TopicTags { get; set; } = new List<TopicTag>();
    public ICollection<TopicRegion> TopicRegions { get; set; } = new List<TopicRegion>();
}
