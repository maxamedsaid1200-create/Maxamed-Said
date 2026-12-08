using System.ComponentModel.DataAnnotations;
using Dsmnetwork.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dsmnetwork.ViewModels;

public class DashboardViewModel
{
    public int Programs { get; init; }
    public int Episodes { get; init; }
    public int Topics { get; init; }
    public int Regions { get; init; }
    public int Events { get; init; }
    public int Published { get; init; }
    public int Drafts { get; init; }
    public int Archived { get; init; }
    public int UnreadMessages { get; init; }
    public IReadOnlyList<StatusBreakdown> Breakdown { get; init; } = [];
    public IReadOnlyList<ActivityItem> Recent { get; init; } = [];
    public IReadOnlyList<Event> UpcomingEvents { get; init; } = [];
}

public record StatusBreakdown(string Label, string Icon, string Controller, int Published, int Draft, int Archived)
{
    public int Total => Published + Draft + Archived;
}

public class ActivityItem
{
    public string Type { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public ContentStatus Status { get; init; }
    public DateTime UpdatedAt { get; init; }
    public string EditUrl { get; set; } = string.Empty;
    public int Id { get; init; }
    public string Controller { get; init; } = string.Empty;
}

/// <summary>Query-string filters shared by the admin list pages.</summary>
public class AdminListFilter
{
    public string? Q { get; set; }
    public ContentStatus? Status { get; set; }
    public int? CategoryId { get; set; }
    public int? ProgramId { get; set; }
    public int Page { get; set; } = 1;
    public bool HasFilters => !string.IsNullOrWhiteSpace(Q) || Status.HasValue || CategoryId.HasValue || ProgramId.HasValue;
}

public class AdminListViewModel<T>
{
    public PagedResult<T> Items { get; init; } = new();
    public AdminListFilter Filter { get; init; } = new();
    public IEnumerable<SelectListItem> CategoryOptions { get; init; } = [];
    public IEnumerable<SelectListItem> ProgramOptions { get; init; } = [];
    public bool ShowStatusFilter { get; init; } = true;

    public ListToolbarModel Toolbar => new()
    {
        Filter = Filter,
        CategoryOptions = CategoryOptions,
        ProgramOptions = ProgramOptions,
        ShowStatusFilter = ShowStatusFilter,
        TotalCount = Items.TotalCount
    };
}

public class ListToolbarModel
{
    public AdminListFilter Filter { get; init; } = new();
    public IEnumerable<SelectListItem> CategoryOptions { get; init; } = [];
    public IEnumerable<SelectListItem> ProgramOptions { get; init; } = [];
    public bool ShowStatusFilter { get; init; }
    public int TotalCount { get; init; }
}

/// <summary>Model for the shared row action menu (edit, preview, publish/unpublish, delete).</summary>
public class RowActionsModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public ContentStatus? Status { get; init; }
    public string? PreviewUrl { get; init; }
    public string DeleteWarning { get; init; } = "This cannot be undone.";
}

public record PickerOption(int Id, string Label, string? Hint = null);

/// <summary>Checkbox list used for regions and tags.</summary>
public class CheckboxPickerModel
{
    public string FieldName { get; init; } = string.Empty;
    public IReadOnlyList<PickerOption> Options { get; init; } = [];
    public int[] Selected { get; init; } = [];
    public string EmptyMessage { get; init; } = "Nothing to choose from yet.";
}

/// <summary>Row shown in the Categories, Tags and Authors lists.</summary>
public class TaxonomyRow
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Slug { get; init; }
    public string? Detail { get; init; }
    public string? Description { get; init; }
    public string? ImageUrl { get; init; }
    public CategoryScope? Scope { get; init; }
    public int Usage { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public class LoginViewModel
{
    [Required, StringLength(100), Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8), Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match."), Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
