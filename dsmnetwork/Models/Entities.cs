namespace Dsmnetwork.Models;

/// <summary>
/// Base class for every editable record. CreatedAt/UpdatedAt are maintained by ApplicationDbContext.
/// </summary>
public abstract class AuditableEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Content that is addressed publicly by a unique slug.</summary>
public interface ISlugEntity
{
    int Id { get; }
    string Slug { get; set; }
}

/// <summary>Content that follows the Draft → Published → Archived workflow with a publication date.</summary>
public interface IPublishable
{
    ContentStatus Status { get; }
    DateTime PublishedAt { get; }
}

// ---------------------------------------------------------------------------
// Many-to-many join entities
// ---------------------------------------------------------------------------

public class ProgramRegion
{
    public int ProgramId { get; set; }
    public MediaProgram? Program { get; set; }
    public int RegionId { get; set; }
    public Region? Region { get; set; }
}

public class TopicRegion
{
    public int TopicId { get; set; }
    public Topic? Topic { get; set; }
    public int RegionId { get; set; }
    public Region? Region { get; set; }
}

public class EventRegion
{
    public int EventId { get; set; }
    public Event? Event { get; set; }
    public int RegionId { get; set; }
    public Region? Region { get; set; }
}

public class TopicTag
{
    public int TopicId { get; set; }
    public Topic? Topic { get; set; }
    public int TagId { get; set; }
    public Tag? Tag { get; set; }
}
