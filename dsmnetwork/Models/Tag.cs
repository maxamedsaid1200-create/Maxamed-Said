using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

public class Tag : AuditableEntity, ISlugEntity
{
    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Slug { get; set; } = string.Empty;

    public ICollection<TopicTag> TopicTags { get; set; } = new List<TopicTag>();
}
