using Dsmnetwork.Models;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IDataProtectionKeyContext
{
    /// <summary>
    /// Keys that encrypt sign-in cookies and anti-forgery tokens. Kept in the database so they survive
    /// restarts and redeploys on hosts with temporary disks (e.g. Render), keeping administrators signed in.
    /// </summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<MediaProgram> Programs => Set<MediaProgram>();
    public DbSet<ProgramEpisode> ProgramEpisodes => Set<ProgramEpisode>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<ProgramRegion> ProgramRegions => Set<ProgramRegion>();
    public DbSet<TopicRegion> TopicRegions => Set<TopicRegion>();
    public DbSet<EventRegion> EventRegions => Set<EventRegion>();
    public DbSet<TopicTag> TopicTags => Set<TopicTag>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    /// <summary>
    /// All tables live in the "app" schema. Supabase only exposes the "public" schema through its
    /// auto-generated REST/GraphQL API, so keeping the tables here means the anon/public API keys
    /// cannot read or change them (including the Identity password hashes).
    /// </summary>
    public const string Schema = "app";

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // PostgreSQL "timestamp with time zone" only accepts UTC DateTime values. Every date in this app is
        // treated as UTC, so mark values as UTC when writing and when reading.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcNullableDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema);

        builder.Entity<MediaProgram>(entity =>
        {
            entity.ToTable("Programs");
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => new { x.Status, x.PublishedAt });
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne(x => x.Category).WithMany(x => x.Programs)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.Author).WithMany(x => x.Programs)
                .HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ProgramEpisode>(entity =>
        {
            entity.HasIndex(x => new { x.ProgramId, x.EpisodeNumber }).IsUnique();
            entity.HasIndex(x => new { x.Status, x.PublishedAt });
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne(x => x.Program).WithMany(x => x.Episodes)
                .HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Topic>(entity =>
        {
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => new { x.Status, x.PublishedAt });
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne(x => x.Category).WithMany(x => x.Topics)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.Author).WithMany(x => x.Topics)
                .HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Event>(entity =>
        {
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => new { x.Status, x.StartAt });
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne(x => x.Category).WithMany(x => x.Events)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            entity.Ignore(x => x.EffectiveEnd);
        });

        builder.Entity<Region>(entity =>
        {
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => x.Status);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            // SQL Server does not allow cascading self-references; children are detached in code before delete.
            entity.HasOne(x => x.ParentRegion).WithMany(x => x.ChildRegions)
                .HasForeignKey(x => x.ParentRegionId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        builder.Entity<Category>(entity =>
        {
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.Property(x => x.Scope).HasConversion<string>().HasMaxLength(20);
        });

        builder.Entity<Tag>().HasIndex(x => x.Slug).IsUnique();
        builder.Entity<Author>().HasIndex(x => x.Name);
        builder.Entity<ContactMessage>().HasIndex(x => new { x.IsRead, x.CreatedAt });

        builder.Entity<ProgramRegion>(entity =>
        {
            entity.HasKey(x => new { x.ProgramId, x.RegionId });
            entity.HasOne(x => x.Program).WithMany(x => x.ProgramRegions).HasForeignKey(x => x.ProgramId);
            entity.HasOne(x => x.Region).WithMany(x => x.ProgramRegions).HasForeignKey(x => x.RegionId);
        });

        builder.Entity<TopicRegion>(entity =>
        {
            entity.HasKey(x => new { x.TopicId, x.RegionId });
            entity.HasOne(x => x.Topic).WithMany(x => x.TopicRegions).HasForeignKey(x => x.TopicId);
            entity.HasOne(x => x.Region).WithMany(x => x.TopicRegions).HasForeignKey(x => x.RegionId);
        });

        builder.Entity<EventRegion>(entity =>
        {
            entity.HasKey(x => new { x.EventId, x.RegionId });
            entity.HasOne(x => x.Event).WithMany(x => x.EventRegions).HasForeignKey(x => x.EventId);
            entity.HasOne(x => x.Region).WithMany(x => x.EventRegions).HasForeignKey(x => x.RegionId);
        });

        builder.Entity<TopicTag>(entity =>
        {
            entity.HasKey(x => new { x.TopicId, x.TagId });
            entity.HasOne(x => x.Topic).WithMany(x => x.TopicTags).HasForeignKey(x => x.TopicId);
            entity.HasOne(x => x.Tag).WithMany(x => x.TopicTags).HasForeignKey(x => x.TagId);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        TouchTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        TouchTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void TouchTimestamps()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Property(x => x.CreatedAt).IsModified = false;
            }
        }
    }
}
