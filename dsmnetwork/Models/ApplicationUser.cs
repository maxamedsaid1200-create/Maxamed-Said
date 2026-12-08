using Microsoft.AspNetCore.Identity;

namespace Dsmnetwork.Models;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
}

public static class AppRoles
{
    public const string Administrator = "Administrator";
}
