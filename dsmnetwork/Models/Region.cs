using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

/// <summary>Geographic classification. Regions can be nested (e.g. Africa → East Africa → Kenya).</summary>
public enum RegionType
{
    Global = 0,
    Continent = 1,
    [Display(Name = "Regional group")] RegionalGroup = 2,
    Country = 3
}

public class Region : AuditableEntity, ISlugEntity
{
    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(180)]
    public string Slug { get; set; } = string.Empty;

    [StringLength(400)]
    public string? Summary { get; set; }

    public string? Description { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    public RegionType Type { get; set; } = RegionType.RegionalGroup;

    /// <summary>Optional parent region, which lets countries sit inside regional groups and continents.</summary>
    public int? ParentRegionId { get; set; }
    public Region? ParentRegion { get; set; }
    public ICollection<Region> ChildRegions { get; set; } = new List<Region>();

    /// <summary>Comma-separated list of related countries, used for regional groups.</summary>
    [StringLength(600)]
    public string? Countries { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Draft;

    [StringLength(160)]
    public string? SeoTitle { get; set; }

    [StringLength(320)]
    public string? SeoDescription { get; set; }

    public ICollection<ProgramRegion> ProgramRegions { get; set; } = new List<ProgramRegion>();
    public ICollection<TopicRegion> TopicRegions { get; set; } = new List<TopicRegion>();
    public ICollection<EventRegion> EventRegions { get; set; } = new List<EventRegion>();
}
