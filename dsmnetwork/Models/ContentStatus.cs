namespace Dsmnetwork.Models;

/// <summary>Publishing workflow state. Only Published content is visible on the public site.</summary>
public enum ContentStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2
}
