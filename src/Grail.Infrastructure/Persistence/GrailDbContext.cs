using Grail.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Grail.Infrastructure.Persistence;

public sealed class GrailDbContext : DbContext
{
    public GrailDbContext(DbContextOptions<GrailDbContext> options) : base(options)
    {
    }

    public DbSet<CodexArticle> CodexArticles => Set<CodexArticle>();
    public DbSet<Mechanic> Mechanics => Set<Mechanic>();
    public DbSet<MechanicImplementation> MechanicImplementations => Set<MechanicImplementation>();
    public DbSet<SceneBlueprint> SceneBlueprints => Set<SceneBlueprint>();
    public DbSet<Demonstration> Demonstrations => Set<Demonstration>();
    public DbSet<ProjectTemplate> ProjectTemplates => Set<ProjectTemplate>();
    public DbSet<CodeSnippet> CodeSnippets => Set<CodeSnippet>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();
    public DbSet<RecentlyViewedItem> RecentlyViewed => Set<RecentlyViewedItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CodexArticle>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.Category, x.Slug }).IsUnique();
            b.Property(x => x.Slug).HasMaxLength(120).IsRequired();
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Mechanic>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.Slug).IsUnique();
            b.Property(x => x.Slug).HasMaxLength(120).IsRequired();
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.HasMany(x => x.Implementations)
             .WithOne(x => x.Mechanic)
             .HasForeignKey(x => x.MechanicId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MechanicImplementation>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.MechanicId, x.Engine }).IsUnique();
        });

        modelBuilder.Entity<SceneBlueprint>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<Demonstration>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<ProjectTemplate>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<CodeSnippet>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<Bookmark>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.EntityKind, x.Slug }).IsUnique();
        });

        modelBuilder.Entity<RecentlyViewedItem>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.EntityKind, x.Slug }).IsUnique();
        });
    }
}
