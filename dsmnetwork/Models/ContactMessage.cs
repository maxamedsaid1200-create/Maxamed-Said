using System.ComponentModel.DataAnnotations;

namespace Dsmnetwork.Models;

/// <summary>Message submitted through the public contact form; readable in the admin inbox.</summary>
public class ContactMessage : AuditableEntity
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [StringLength(150)]
    public string? Subject { get; set; }

    [Required, StringLength(4000)]
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }
}
