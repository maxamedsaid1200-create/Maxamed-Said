namespace Dsmnetwork.Models;

/// <summary>Site-wide settings bound from the "Site" section of appsettings.json.</summary>
public class SiteOptions
{
    public const string SectionName = "Site";

    public string Name { get; set; } = "DSMNETWORK";
    public string Tagline { get; set; } = "Ideas worth carrying forward";
    public string Description { get; set; } = "DSMNETWORK is a publishing platform for programs, ideas, places and the people moving them forward.";
    public string? ContactEmail { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public SocialLinks Social { get; set; } = new();
}

public class SocialLinks
{
    public string? X { get; set; }
    public string? Facebook { get; set; }
    public string? LinkedIn { get; set; }
    public string? YouTube { get; set; }
    public string? Instagram { get; set; }
}
