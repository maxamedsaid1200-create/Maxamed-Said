using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

public class Author : AuditableEntity
{
    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(120)]
    public string? JobTitle { get; set; }

    [StringLength(600)]
    public string? Bio { get; set; }

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }

    [StringLength(500)]
    public string? AvatarUrl { get; set; }

    public ICollection<MediaProgram> Programs { get; set; } = new List<MediaProgram>();
    public ICollection<Topic> Topics { get; set; } = new List<Topic>();
}
