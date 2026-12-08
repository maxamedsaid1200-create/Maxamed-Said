using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

/// <summary>Which kind of content a category can be assigned to.</summary>
public enum CategoryScope
{
    [Display(Name = "All content")] All = 0,
    Programs = 1,
    Topics = 2,
    Events = 3
}

public class Category : AuditableEntity, ISlugEntity
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Slug { get; set; } = string.Empty;

    public CategoryScope Scope { get; set; } = CategoryScope.All;

    [StringLength(400)]
    public string? Description { get; set; }

    public ICollection<MediaProgram> Programs { get; set; } = new List<MediaProgram>();
    public ICollection<Topic> Topics { get; set; } = new List<Topic>();
    public ICollection<Event> Events { get; set; } = new List<Event>();
}
