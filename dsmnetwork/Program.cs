using Dsmnetwork.Data;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Optional per-machine settings file (git-ignored) for the connection string and admin password.
// It works whichever way the app is started (Visual Studio, dotnet run, a published build).
builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);

// Always read this machine's user secrets (dotnet user-secrets), even when Visual Studio starts the app without
// the "Development" environment. On a server there is no secret store, so this does nothing there.
builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true, reloadOnChange: false);

// PostgreSQL (Supabase) connection string. Keep it out of source control: in development it comes from
// user-secrets, on a server from the ConnectionStrings__DefaultConnection environment variable. See README.md.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "The database connection string is missing. Set it with:\n" +
        "  dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Host=...;Port=5432;Database=postgres;Username=...;Password=...;SSL Mode=Require\" --project dsmnetwork\n" +
        "or the ConnectionStrings__DefaultConnection environment variable (see README.md).");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", ApplicationDbContext.Schema)));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Visitors sign up and sign in with their email address; administrators keep a username. Emails must be unique.
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        // At least 8 characters containing letters and at least one digit.
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

// Store the data-protection keys (used for sign-in cookies and anti-forgery tokens) in the database,
// so they survive restarts and redeploys on hosts with temporary disks such as Render.
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<ApplicationDbContext>()
    .SetApplicationName("dsmnetwork");

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "dsmnetwork.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/account/login";
    options.LogoutPath = "/account/logout";
    options.AccessDeniedPath = "/account/accessdenied";
    // Admin pages send visitors to the admin sign-in page; every other page uses the public one.
    options.Events.OnRedirectToLogin = context =>
    {
        var target = context.Request.Path.StartsWithSegments("/admin") ? "/admin/account/login" : "/account/login";
        context.Response.Redirect($"{target}?ReturnUrl={Uri.EscapeDataString(context.Request.Path + context.Request.QueryString)}");
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.Redirect(context.Request.Path.StartsWithSegments("/admin") ? "/admin/account/accessdenied" : "/account/accessdenied");
        return Task.CompletedTask;
    };
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.Configure<SiteOptions>(builder.Configuration.GetSection(SiteOptions.SectionName));
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddControllersWithViews(options =>
{
    // Every POST/PUT/DELETE requires a valid anti-forgery token.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddScoped<ContentService>();
builder.Services.AddScoped<ImageService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "SAMEORIGIN";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

// UseStaticFiles (rather than MapStaticAssets) so images uploaded at runtime to wwwroot/uploads are served.
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "admin",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

await SeedData.InitializeAsync(app.Services, app.Configuration, app.Logger);

app.Run();
