using System.Security.Claims;
using Dsmnetwork.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Dsmnetwork.Services;

/// <summary>Adds the display name to the sign-in cookie so pages can greet the user without a database query.</summary>
public class AppClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    public const string DisplayNameClaim = "display_name";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        var name = !string.IsNullOrWhiteSpace(user.DisplayName) ? user.DisplayName : user.UserName;
        if (!string.IsNullOrWhiteSpace(name)) identity.AddClaim(new Claim(DisplayNameClaim, name));
        return identity;
    }
}
