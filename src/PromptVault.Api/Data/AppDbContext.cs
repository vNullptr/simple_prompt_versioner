using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Entities;

namespace PromptVault.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Prompt> Prompts => Set<Prompt>();
    public DbSet<PromptVersion> PromptVersions => Set<PromptVersion>();
    public DbSet<Tag> Tags => Set<Tag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigurePrompt(modelBuilder);
        ConfigurePromptVersion(modelBuilder);
        ConfigureTag(modelBuilder);
    }

    private static void ConfigurePrompt(ModelBuilder modelBuilder)
    {
        var prompt = modelBuilder.Entity<Prompt>();
        prompt.Property(p => p.Name).HasMaxLength(64).IsRequired();
        prompt.Property(p => p.Title).HasMaxLength(120).IsRequired();
        prompt.Property(p => p.Description).HasMaxLength(500);
        prompt.HasIndex(p => p.Name).IsUnique();
        prompt.HasIndex(p => p.UpdatedAt);
        prompt.HasMany(p => p.Tags)
            .WithMany(t => t.Prompts)
            .UsingEntity<Dictionary<string, object>>(
                "PromptTag",
                right => right.HasOne<Tag>().WithMany().HasForeignKey("TagId"),
                left => left.HasOne<Prompt>().WithMany().HasForeignKey("PromptId"),
                join => join.HasKey("PromptId", "TagId"));
    }

    private static void ConfigurePromptVersion(ModelBuilder modelBuilder)
    {
        var version = modelBuilder.Entity<PromptVersion>();
        version.Property(v => v.Template).IsRequired();
        version.Property(v => v.Model).HasMaxLength(64).IsRequired();
        version.Property(v => v.ChangeNote).HasMaxLength(200);
        version.HasIndex(v => new { v.PromptId, v.VersionNumber }).IsUnique();
        version.HasOne(v => v.Prompt)
            .WithMany(p => p.Versions)
            .HasForeignKey(v => v.PromptId)
            .OnDelete(DeleteBehavior.Cascade);
        version.ToTable(t => t.HasCheckConstraint("CK_PromptVersions_Temperature", "\"Temperature\" BETWEEN 0 AND 2"));
    }

    private static void ConfigureTag(ModelBuilder modelBuilder)
    {
        var tag = modelBuilder.Entity<Tag>();
        tag.Property(t => t.Name).HasMaxLength(32).IsRequired();
        tag.HasIndex(t => t.Name).IsUnique();
    }
}
