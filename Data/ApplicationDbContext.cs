using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Data.Entities;

namespace SampleBlazorAIChat.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Conversation> Conversations { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<ConversationFile> Files { get; set; }
    public DbSet<AppConfiguration> Configurations { get; set; }
    public DbSet<UserPreference> UserPreferences { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Conversation entity configuration
        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(500);
            entity.Property(e => e.CreatedAt)
                .IsRequired();
            entity.Property(e => e.UpdatedAt)
                .IsRequired();
            entity.Property(e => e.ModelUsed)
                .HasMaxLength(100);
            entity.Property(e => e.SystemPrompt)
                .HasMaxLength(2000);
            entity.Property(e => e.IsFavorite)
                .IsRequired()
                .HasDefaultValue(false);
            entity.Property(e => e.IsArchived)
                .IsRequired()
                .HasDefaultValue(false);

            // Configure relationship with Messages
            entity.HasMany(c => c.Messages)
                .WithOne(m => m.Conversation)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure relationship with Files
            entity.HasMany(c => c.Files)
                .WithOne(f => f.Conversation)
                .HasForeignKey(f => f.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Message entity configuration
        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content)
                .IsRequired()
                .HasMaxLength(10000);
            entity.Property(e => e.Role)
                .IsRequired()
                .HasMaxLength(20);
            entity.Property(e => e.Model)
                .HasMaxLength(100);
            entity.Property(e => e.TokenCount)
                .HasDefaultValue(0);
            entity.Property(e => e.CreatedAt)
                .IsRequired();

            // Configure relationship with Conversation
            entity.HasOne(m => m.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId);
        });

        // ConversationFile entity configuration
        modelBuilder.Entity<ConversationFile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName)
                .IsRequired()
                .HasMaxLength(255);
            entity.Property(e => e.OriginalFileName)
                .IsRequired()
                .HasMaxLength(255);
            entity.Property(e => e.ContentType)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.Size)
                .IsRequired();
            entity.Property(e => e.UploadedAt)
                .IsRequired();

            // Configure relationship with Conversation
            entity.HasOne(f => f.Conversation)
                .WithMany(c => c.Files)
                .HasForeignKey(f => f.ConversationId);
        });

        // AppConfiguration entity configuration
        modelBuilder.Entity<AppConfiguration>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Key)
                .IsRequired()
                .HasMaxLength(255);
            entity.Property(e => e.Value)
                .IsRequired();
            entity.Property(e => e.IsEncrypted)
                .IsRequired();
            entity.Property(e => e.CreatedAt)
                .IsRequired();
            entity.Property(e => e.UpdatedAt)
                .IsRequired();

            // Create unique index on Key
            entity.HasIndex(e => e.Key).IsUnique();
        });

        // UserPreference entity configuration
        modelBuilder.Entity<UserPreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Key)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.Value)
                .IsRequired()
                .HasMaxLength(1000);
            entity.Property(e => e.Category)
                .HasMaxLength(50);
            entity.Property(e => e.IsEncrypted)
                .IsRequired()
                .HasDefaultValue(false);
            entity.Property(e => e.CreatedAt)
                .IsRequired();
            entity.Property(e => e.UpdatedAt)
                .IsRequired();

            // Create unique index on Key
            entity.HasIndex(e => e.Key).IsUnique();
        });
    }
}