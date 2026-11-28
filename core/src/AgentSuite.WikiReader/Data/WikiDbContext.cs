using AgentSuite.WikiReader.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentSuite.WikiReader.Data;

/// <summary>
/// Strikt schreibgeschützter EF-Core-Lesekontext auf die autarke Django-Wiki-Datenbank (`wiki.db`).
/// Warum: Das C#-Core-Backend darf Prozessanleitungen ausschließlich lesen; redaktionelle Änderungen
/// erfolgen ausschließlich im entkoppelten Django-Admin-Panel.
/// </summary>
public class WikiDbContext : DbContext
{
    public WikiDbContext(DbContextOptions<WikiDbContext> options) : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    public DbSet<WikiArticleRecord> Articles => Set<WikiArticleRecord>();
    public DbSet<ArticleScreenshotRecord> Screenshots => Set<ArticleScreenshotRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<WikiArticleRecord>(entity =>
        {
            entity.ToTable("knowledge_wikiarticle");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Slug).HasColumnName("slug");
            entity.Property(e => e.Title).HasColumnName("title");
            entity.Property(e => e.Category).HasColumnName("category");
            entity.Property(e => e.Summary).HasColumnName("summary");
            entity.Property(e => e.ContentMarkdown).HasColumnName("content_markdown");
            entity.Property(e => e.IsPublished).HasColumnName("is_published");
            entity.Property(e => e.Author).HasColumnName("author");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        });

        modelBuilder.Entity<ArticleScreenshotRecord>(entity =>
        {
            entity.ToTable("knowledge_articlescreenshot");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ArticleId).HasColumnName("article_id");
            entity.Property(e => e.Image).HasColumnName("image");
            entity.Property(e => e.Caption).HasColumnName("caption");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.UploadedAt).HasColumnName("uploaded_at");

            entity.HasOne(e => e.Article)
                .WithMany(a => a.Screenshots)
                .HasForeignKey(e => e.ArticleId);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("WikiDbContext ist strikt schreibgeschützt (Read-Only).");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("WikiDbContext ist strikt schreibgeschützt (Read-Only).");
}
