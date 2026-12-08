using System.ComponentModel.DataAnnotations;
using Dsmnetwork.Helpers;
using Dsmnetwork.Models;

namespace Dsmnetwork.ViewModels;

public interface IPagination
{
    int Page { get; }
    int TotalPages { get; }
    int TotalCount { get; }
}

public class PagedResult<T> : IPagination
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalCount { get; init; }
    public int TotalPages { get; init; } = 1;
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

/// <summary>A content item of any type, used where programs, topics and events appear side by side.</summary>
public class ContentCard
{
    public string Type { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string? ImageUrl { get; init; }
    public string? Category { get; init; }
    public DateTime? Date { get; init; }
    public string Url { get; set; } = string.Empty;
}

public class SiteStats
{
    public int Programs { get; init; }
    public int Episodes { get; init; }
    public int Topics { get; init; }
    public int Regions { get; init; }
    public int Events { get; init; }
}

public class HomeViewModel
{
    public IReadOnlyList<ContentCard> Featured { get; init; } = [];
    public IReadOnlyList<MediaProgram> LatestPrograms { get; init; } = [];
    public IReadOnlyList<Topic> Topics { get; init; } = [];
    public IReadOnlyList<Region> Regions { get; init; } = [];
    public IReadOnlyList<Event> UpcomingEvents { get; init; } = [];
    public SiteStats Stats { get; init; } = new();
}

public class AboutViewModel
{
    public SiteStats Stats { get; init; } = new();
    public IReadOnlyList<Author> Team { get; init; } = [];
}

public class ProgramListViewModel
{
    public PagedResult<MediaProgram> Programs { get; init; } = new();
    public IReadOnlyList<Category> Categories { get; init; } = [];
    public Category? ActiveCategory { get; init; }
}

public class ProgramDetailsViewModel
{
    public MediaProgram Program { get; init; } = null!;
    public IReadOnlyList<ProgramEpisode> Episodes { get; init; } = [];
    public IReadOnlyList<MediaProgram> Related { get; init; } = [];
}

public class EpisodeDetailsViewModel
{
    public ProgramEpisode Episode { get; init; } = null!;
    public MediaProgram Program { get; init; } = null!;
    public ProgramEpisode? Previous { get; init; }
    public ProgramEpisode? Next { get; init; }
    public IReadOnlyList<ProgramEpisode> MoreEpisodes { get; init; } = [];
    public string? EmbedUrl => VideoEmbed.ToEmbedUrl(Episode.VideoUrl);
}

public class TopicListViewModel
{
    public PagedResult<Topic> Topics { get; init; } = new();
    public IReadOnlyList<Category> Categories { get; init; } = [];
    public IReadOnlyList<Tag> PopularTags { get; init; } = [];
    public Category? ActiveCategory { get; init; }
    public Tag? ActiveTag { get; init; }
}

public class TopicDetailsViewModel
{
    public Topic Topic { get; init; } = null!;
    public IReadOnlyList<Topic> Related { get; init; } = [];
    public string ShareUrl { get; init; } = string.Empty;
    public int ReadingMinutes => TextFormatter.ReadingMinutes(Topic.Content);
}

public class RegionGroup
{
    public RegionType Type { get; init; }
    public string Heading { get; init; } = string.Empty;
    public IReadOnlyList<Region> Regions { get; init; } = [];
}

public class RegionDetailsViewModel
{
    public Region Region { get; init; } = null!;
    public IReadOnlyList<Region> SubRegions { get; init; } = [];
    public IReadOnlyList<MediaProgram> Programs { get; init; } = [];
    public IReadOnlyList<Topic> Topics { get; init; } = [];
    public IReadOnlyList<Topic> Articles { get; init; } = [];
    public IReadOnlyList<Event> UpcomingEvents { get; init; } = [];
    public IReadOnlyList<Event> PastEvents { get; init; } = [];
    public bool HasContent => Programs.Count + Topics.Count + Articles.Count + UpcomingEvents.Count + PastEvents.Count > 0;
}

public class EventListViewModel
{
    public PagedResult<Event> Events { get; init; } = new();
    public string Mode { get; init; } = "all";
    public string Heading { get; init; } = "Events";
    public string Intro { get; init; } = string.Empty;
    public int UpcomingCount { get; init; }
    public int PastCount { get; init; }
}

public class EventDetailsViewModel
{
    public Event Event { get; init; } = null!;
    public IReadOnlyList<Event> Related { get; init; } = [];
    public EventTiming Timing => Event.GetTiming();
}

public class SearchViewModel
{
    public string? Q { get; init; }
    public string Type { get; init; } = "all";
    public string? Category { get; init; }
    public string? Region { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public PagedResult<ContentCard> Results { get; init; } = new();
    public IReadOnlyDictionary<string, int> TypeCounts { get; init; } = new Dictionary<string, int>();
    public IReadOnlyList<Category> Categories { get; init; } = [];
    public IReadOnlyList<Region> Regions { get; init; } = [];
    public bool HasCriteria { get; init; }
    public bool HasFilters => !string.IsNullOrEmpty(Category) || !string.IsNullOrEmpty(Region) || From.HasValue || To.HasValue;
}

public class ContactViewModel
{
    [Required(ErrorMessage = "Fadlan geli magacaaga."),
     StringLength(100, ErrorMessage = "Magacu waa inuusan ka badnayn 100 xaraf."), Display(Name = "Magacaaga")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Fadlan geli cinwaanka iimeelkaaga."),
     EmailAddress(ErrorMessage = "Fadlan geli cinwaan iimeel oo sax ah."),
     StringLength(200, ErrorMessage = "Iimeelku waa inuusan ka badnayn 200 xaraf."), Display(Name = "Cinwaanka iimeelka")]
    public string Email { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "Mowduucu waa inuusan ka badnayn 150 xaraf."), Display(Name = "Mowduuca")]
    public string? Subject { get; set; }

    [Required(ErrorMessage = "Fadlan qor fariintaada."),
     StringLength(4000, MinimumLength = 10, ErrorMessage = "Fariintu waa inay noqotaa 10 ilaa 4000 xaraf."), Display(Name = "Fariinta")]
    public string Message { get; set; } = string.Empty;
}

public class RegisterViewModel
{
    [Required, StringLength(80, MinimumLength = 2), Display(Name = "Full name")]
    public string DisplayName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200), Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The passwords do not match."), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class SignInViewModel
{
    [Required, StringLength(200), Display(Name = "Email or username")]
    public string Login { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ProfileViewModel
{
    [Required, StringLength(80, MinimumLength = 2), Display(Name = "Full name")]
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public bool IsAdministrator { get; set; }
}
