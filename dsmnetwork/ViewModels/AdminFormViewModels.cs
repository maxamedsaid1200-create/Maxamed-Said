using System.ComponentModel.DataAnnotations;
using Dsmnetwork.Models;
using Dsmnetwork.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Dsmnetwork.ViewModels;

/// <summary>
/// Image handling shared by every form: keep the current image, pick one from the library,
/// upload a new file, or remove it.
/// </summary>
public abstract class ImageFormModel
{
    public string? ImageUrl { get; set; }

    [Display(Name = "Upload image")]
    public IFormFile? ImageFile { get; set; }

    public bool RemoveImage { get; set; }

    [ValidateNever]
    public IReadOnlyList<LibraryImage> ImageLibrary { get; set; } = [];
}

public static class FormDefaults
{
    /// <summary>Published items dated slightly in the future (typically local time entered as UTC, e.g. Somalia UTC+3) go live now; larger gaps stay scheduled.</summary>
    public static DateTime Effective(DateTime publishedAt, ContentStatus status)
    {
        var now = Now();
        return status == ContentStatus.Published && publishedAt > now && publishedAt <= now.AddHours(14) ? now : publishedAt;
    }

    /// <summary>Current UTC time rounded down to the minute (matches datetime-local inputs).</summary>
    public static DateTime Now()
    {
        var now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc);
    }
}

public class ProgramFormViewModel : ImageFormModel
{
    public int Id { get; set; }

    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    [StringLength(200), Display(Name = "URL slug")]
    public string? Slug { get; set; }

    [Required, StringLength(400), Display(Name = "Short description")]
    public string ShortDescription { get; set; } = string.Empty;

    [Display(Name = "Full description")]
    public string? FullDescription { get; set; }

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "Author")]
    public int? AuthorId { get; set; }

    [Display(Name = "Publication date")]
    public DateTime PublishedAt { get; set; } = FormDefaults.Now();

    public ContentStatus Status { get; set; } = ContentStatus.Published;

    [Display(Name = "Feature on the homepage")]
    public bool IsFeatured { get; set; }

    [StringLength(160), Display(Name = "SEO title")]
    public string? SeoTitle { get; set; }

    [StringLength(320), Display(Name = "SEO description")]
    public string? SeoDescription { get; set; }

    public int[] RegionIds { get; set; } = [];

    [ValidateNever] public IEnumerable<SelectListItem> CategoryOptions { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> AuthorOptions { get; set; } = [];
    [ValidateNever] public IReadOnlyList<Region> RegionOptions { get; set; } = [];
    [ValidateNever] public IReadOnlyList<ProgramEpisode> Episodes { get; set; } = [];

    public static ProgramFormViewModel FromEntity(MediaProgram item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Slug = item.Slug,
        ShortDescription = item.ShortDescription,
        FullDescription = item.FullDescription,
        CategoryId = item.CategoryId,
        AuthorId = item.AuthorId,
        PublishedAt = item.PublishedAt,
        Status = item.Status,
        IsFeatured = item.IsFeatured,
        SeoTitle = item.SeoTitle,
        SeoDescription = item.SeoDescription,
        ImageUrl = item.ImageUrl,
        RegionIds = item.ProgramRegions.Select(x => x.RegionId).ToArray()
    };

    public void ApplyTo(MediaProgram item)
    {
        item.Title = Title.Trim();
        item.ShortDescription = ShortDescription.Trim();
        item.FullDescription = FullDescription?.Trim();
        item.CategoryId = CategoryId;
        item.AuthorId = AuthorId;
        item.PublishedAt = FormDefaults.Effective(PublishedAt, Status);
        item.Status = Status;
        item.IsFeatured = IsFeatured;
        item.SeoTitle = SeoTitle?.Trim();
        item.SeoDescription = SeoDescription?.Trim();
    }
}

public class EpisodeFormViewModel : ImageFormModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the program this episode belongs to."), Display(Name = "Program")]
    public int ProgramId { get; set; }

    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 9999), Display(Name = "Episode number")]
    public int EpisodeNumber { get; set; } = 1;

    public string? Description { get; set; }

    [Url(ErrorMessage = "Enter a full video address starting with https://"), StringLength(500), Display(Name = "Video URL")]
    public string? VideoUrl { get; set; }

    [Display(Name = "Publication date")]
    public DateTime PublishedAt { get; set; } = FormDefaults.Now();

    [StringLength(30)]
    public string? Duration { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Published;

    [ValidateNever] public IEnumerable<SelectListItem> ProgramOptions { get; set; } = [];
    [ValidateNever] public string? ProgramSlug { get; set; }

    public static EpisodeFormViewModel FromEntity(ProgramEpisode item) => new()
    {
        Id = item.Id,
        ProgramId = item.ProgramId,
        Title = item.Title,
        EpisodeNumber = item.EpisodeNumber,
        Description = item.Description,
        VideoUrl = item.VideoUrl,
        PublishedAt = item.PublishedAt,
        Duration = item.Duration,
        Status = item.Status,
        ImageUrl = item.ThumbnailUrl,
        ProgramSlug = item.Program?.Slug
    };

    public void ApplyTo(ProgramEpisode item)
    {
        item.ProgramId = ProgramId;
        item.Title = Title.Trim();
        item.EpisodeNumber = EpisodeNumber;
        item.Description = Description?.Trim();
        item.VideoUrl = VideoUrl?.Trim();
        item.PublishedAt = FormDefaults.Effective(PublishedAt, Status);
        item.Duration = Duration?.Trim();
        item.Status = Status;
    }
}

public class TopicFormViewModel : ImageFormModel
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(220), Display(Name = "URL slug")]
    public string? Slug { get; set; }

    [Required, StringLength(500), Display(Name = "Short description")]
    public string ShortDescription { get; set; } = string.Empty;

    [Required, Display(Name = "Article content")]
    public string Content { get; set; } = string.Empty;

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "Author")]
    public int? AuthorId { get; set; }

    [Display(Name = "Publication date")]
    public DateTime PublishedAt { get; set; } = FormDefaults.Now();

    public ContentStatus Status { get; set; } = ContentStatus.Published;

    [Display(Name = "Feature on the homepage")]
    public bool IsFeatured { get; set; }

    [StringLength(160), Display(Name = "SEO title")]
    public string? SeoTitle { get; set; }

    [StringLength(320), Display(Name = "SEO description")]
    public string? SeoDescription { get; set; }

    public int[] RegionIds { get; set; } = [];
    public int[] TagIds { get; set; } = [];

    [Display(Name = "New tags")]
    [StringLength(300)]
    public string? NewTags { get; set; }

    [ValidateNever] public IEnumerable<SelectListItem> CategoryOptions { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> AuthorOptions { get; set; } = [];
    [ValidateNever] public IReadOnlyList<Region> RegionOptions { get; set; } = [];
    [ValidateNever] public IReadOnlyList<Tag> TagOptions { get; set; } = [];

    public static TopicFormViewModel FromEntity(Topic item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Slug = item.Slug,
        ShortDescription = item.ShortDescription,
        Content = item.Content,
        CategoryId = item.CategoryId,
        AuthorId = item.AuthorId,
        PublishedAt = item.PublishedAt,
        Status = item.Status,
        IsFeatured = item.IsFeatured,
        SeoTitle = item.SeoTitle,
        SeoDescription = item.SeoDescription,
        ImageUrl = item.ImageUrl,
        RegionIds = item.TopicRegions.Select(x => x.RegionId).ToArray(),
        TagIds = item.TopicTags.Select(x => x.TagId).ToArray()
    };

    public void ApplyTo(Topic item)
    {
        item.Title = Title.Trim();
        item.ShortDescription = ShortDescription.Trim();
        item.Content = Content.Trim();
        item.CategoryId = CategoryId;
        item.AuthorId = AuthorId;
        item.PublishedAt = FormDefaults.Effective(PublishedAt, Status);
        item.Status = Status;
        item.IsFeatured = IsFeatured;
        item.SeoTitle = SeoTitle?.Trim();
        item.SeoDescription = SeoDescription?.Trim();
    }
}

public class RegionFormViewModel : ImageFormModel
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [StringLength(180), Display(Name = "URL slug")]
    public string? Slug { get; set; }

    [StringLength(400), Display(Name = "Short summary")]
    public string? Summary { get; set; }

    [Display(Name = "Region overview")]
    public string? Description { get; set; }

    [Display(Name = "Geographic classification")]
    public RegionType Type { get; set; } = RegionType.RegionalGroup;

    [Display(Name = "Part of")]
    public int? ParentRegionId { get; set; }

    [StringLength(600), Display(Name = "Related countries")]
    public string? Countries { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Published;

    [StringLength(160), Display(Name = "SEO title")]
    public string? SeoTitle { get; set; }

    [StringLength(320), Display(Name = "SEO description")]
    public string? SeoDescription { get; set; }

    [ValidateNever] public IEnumerable<SelectListItem> ParentOptions { get; set; } = [];

    public static RegionFormViewModel FromEntity(Region item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Slug = item.Slug,
        Summary = item.Summary,
        Description = item.Description,
        Type = item.Type,
        ParentRegionId = item.ParentRegionId,
        Countries = item.Countries,
        Status = item.Status,
        SeoTitle = item.SeoTitle,
        SeoDescription = item.SeoDescription,
        ImageUrl = item.ImageUrl
    };

    public void ApplyTo(Region item)
    {
        item.Name = Name.Trim();
        item.Summary = Summary?.Trim();
        item.Description = Description?.Trim();
        item.Type = Type;
        item.ParentRegionId = ParentRegionId;
        item.Countries = Countries?.Trim();
        item.Status = Status;
        item.SeoTitle = SeoTitle?.Trim();
        item.SeoDescription = SeoDescription?.Trim();
    }
}

public class EventFormViewModel : ImageFormModel, IValidatableObject
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(220), Display(Name = "URL slug")]
    public string? Slug { get; set; }

    [Required, StringLength(500), Display(Name = "Short description")]
    public string ShortDescription { get; set; } = string.Empty;

    [Display(Name = "Full description")]
    public string? FullDescription { get; set; }

    [Display(Name = "Starts")]
    public DateTime StartAt { get; set; } = FormDefaults.Now().AddDays(14).Date.AddHours(18);

    [Display(Name = "Ends")]
    public DateTime? EndAt { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    [StringLength(60), Display(Name = "Event type")]
    public string? EventType { get; set; }

    [StringLength(150)]
    public string? Organizer { get; set; }

    [Url(ErrorMessage = "Enter a full registration address starting with https://"), StringLength(500), Display(Name = "Registration URL")]
    public string? RegistrationUrl { get; set; }

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Published;

    [Display(Name = "Feature on the homepage")]
    public bool IsFeatured { get; set; }

    [StringLength(160), Display(Name = "SEO title")]
    public string? SeoTitle { get; set; }

    [StringLength(320), Display(Name = "SEO description")]
    public string? SeoDescription { get; set; }

    public int[] RegionIds { get; set; } = [];

    [ValidateNever] public IEnumerable<SelectListItem> CategoryOptions { get; set; } = [];
    [ValidateNever] public IReadOnlyList<Region> RegionOptions { get; set; } = [];
    [ValidateNever] public IReadOnlyList<string> EventTypeSuggestions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndAt.HasValue && EndAt.Value < StartAt)
            yield return new ValidationResult("The end time must be after the start time.", [nameof(EndAt)]);
    }

    public static EventFormViewModel FromEntity(Event item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Slug = item.Slug,
        ShortDescription = item.ShortDescription,
        FullDescription = item.FullDescription,
        StartAt = item.StartAt,
        EndAt = item.EndAt,
        Location = item.Location,
        EventType = item.EventType,
        Organizer = item.Organizer,
        RegistrationUrl = item.RegistrationUrl,
        CategoryId = item.CategoryId,
        Status = item.Status,
        IsFeatured = item.IsFeatured,
        SeoTitle = item.SeoTitle,
        SeoDescription = item.SeoDescription,
        ImageUrl = item.ImageUrl,
        RegionIds = item.EventRegions.Select(x => x.RegionId).ToArray()
    };

    public void ApplyTo(Event item)
    {
        item.Title = Title.Trim();
        item.ShortDescription = ShortDescription.Trim();
        item.FullDescription = FullDescription?.Trim();
        item.StartAt = StartAt;
        item.EndAt = EndAt;
        item.Location = Location?.Trim();
        item.EventType = EventType?.Trim();
        item.Organizer = Organizer?.Trim();
        item.RegistrationUrl = RegistrationUrl?.Trim();
        item.CategoryId = CategoryId;
        item.Status = Status;
        item.IsFeatured = IsFeatured;
        item.SeoTitle = SeoTitle?.Trim();
        item.SeoDescription = SeoDescription?.Trim();
    }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(120), Display(Name = "URL slug")]
    public string? Slug { get; set; }

    [Display(Name = "Used for")]
    public CategoryScope Scope { get; set; } = CategoryScope.All;

    [StringLength(400)]
    public string? Description { get; set; }
}

public class TagFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100), Display(Name = "URL slug")]
    public string? Slug { get; set; }
}

public class AuthorFormViewModel : ImageFormModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(120), Display(Name = "Job title")]
    public string? JobTitle { get; set; }

    [StringLength(600)]
    public string? Bio { get; set; }

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }
}
