using Microsoft.AspNetCore.Identity;

namespace Dsmnetwork.Models;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
}

public static class AppRoles
{
    public const string Administrator = "Administrator";

    /// <summary>Everyone who signs up on the public website. Members cannot open the admin dashboard.</summary>
    public const string Member = "Member";
}
