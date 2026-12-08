using Dsmnetwork.Models;
using Dsmnetwork.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Dsmnetwork.Controllers;

/// <summary>Public sign up, sign in, profile and sign out for website visitors (role "Member").</summary>
[Route("account")]
public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<AccountController> logger) : SiteControllerBase
{
    [HttpGet("register")]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToLocal(returnUrl);
        Seo("Create your account");
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        Seo("Create your account");
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = model.DisplayName.Trim(),
            EmailConfirmed = true   // no e-mail sender is configured yet, so addresses are not verified
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                // Do not reveal whether an address is registered more than Identity already does for sign-up.
                var message = error.Code is "DuplicateUserName" or "DuplicateEmail"
                    ? "An account with this email address already exists. Try signing in instead."
                    : error.Description;
                if (!ModelState.Values.SelectMany(v => v.Errors).Any(e => e.ErrorMessage == message))
                    ModelState.AddModelError(error.Code.StartsWith("Password") ? nameof(model.Password) : nameof(model.Email), message);
            }
            return View(model);
        }

        await userManager.AddToRoleAsync(user, AppRoles.Member);
        await signInManager.SignInAsync(user, isPersistent: false);
        logger.LogInformation("New member account created.");
        TempData["Success"] = $"Welcome, {user.DisplayName}! Your account is ready.";
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToLocal(returnUrl);
        Seo("Sign in");
        return View(new SignInViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(SignInViewModel model)
    {
        Seo("Sign in");
        if (!ModelState.IsValid) return View(model);

        var login = model.Login.Trim();
        var user = login.Contains('@') ? await userManager.FindByEmailAsync(login) : await userManager.FindByNameAsync(login);
        user ??= await userManager.FindByNameAsync(login);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "The email or password is incorrect.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Please try again in 15 minutes.");
            return View(model);
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "The email or password is incorrect.");
            return View(model);
        }

        // Administrators who sign in here without a specific destination land on the admin dashboard.
        if (string.IsNullOrEmpty(model.ReturnUrl) && await userManager.IsInRoleAsync(user, AppRoles.Administrator))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));
        Seo("Your account");
        return View(await BuildProfileAsync(user));
    }

    [Authorize]
    [HttpPost("profile")]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));
        Seo("Your account");

        if (!ModelState.IsValid)
        {
            model.Email = user.Email ?? string.Empty;
            model.IsAdministrator = await userManager.IsInRoleAsync(user, AppRoles.Administrator);
            return View(model);
        }

        user.DisplayName = model.DisplayName.Trim();
        await userManager.UpdateAsync(user);
        await signInManager.RefreshSignInAsync(user);   // refresh the name stored in the cookie
        TempData["Success"] = "Your profile was updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    [HttpGet("password")]
    public IActionResult ChangePassword()
    {
        Seo("Change password");
        return View(new ChangePasswordViewModel());
    }

    [Authorize]
    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        Seo("Change password");
        if (!ModelState.IsValid) return View(model);

        var user = await userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Your password was changed.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet("accessdenied")]
    public IActionResult AccessDenied()
    {
        Seo("Access denied");
        return View();
    }

    private async Task<ProfileViewModel> BuildProfileAsync(ApplicationUser user) => new()
    {
        DisplayName = user.DisplayName ?? string.Empty,
        Email = user.Email ?? string.Empty,
        IsAdministrator = await userManager.IsInRoleAsync(user, AppRoles.Administrator)
    };

    private void Seo(string title)
    {
        SetSeo(title, "Create a free DSMNETWORK account to join the community.");
        ViewData["NoIndex"] = true;
    }

    /// <summary>Only local addresses are allowed, so a crafted link cannot send people to another website.</summary>
    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
}
