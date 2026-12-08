using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Files;
using StudyPlanner.Domain.Flashcards;
using StudyPlanner.Domain.Users;

namespace StudyPlanner.Infrastructure.Persistence;

internal sealed class FlashcardDeckConfiguration : IEntityTypeConfiguration<FlashcardDeck>
{
    public void Configure(EntityTypeBuilder<FlashcardDeck> builder)
    {
        builder.ToTable("flashcard_decks");

        builder.HasKey(d => d.Id).HasName("pk_flashcard_decks");
        builder.Property(d => d.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(d => d.OwnerId).HasColumnName("owner_id");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.OwnerId)
            .HasConstraintName("fk_flashcard_decks_users_owner_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(d => d.UploadedFileId).HasColumnName("uploaded_file_id");
        builder.HasOne<UploadedFile>()
            .WithMany()
            .HasForeignKey(d => d.UploadedFileId)
            .HasConstraintName("fk_flashcard_decks_files_uploaded_file_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(d => d.UploadedFileId).IsUnique().HasDatabaseName("ux_flashcard_decks_uploaded_file_id");

        builder.HasIndex(d => d.OwnerId).HasDatabaseName("ix_flashcard_decks_owner_id");

        builder.Property(d => d.Name).HasColumnName("name").HasMaxLength(FlashcardDeck.NameMaxLength).IsRequired();

        builder.Property(d => d.CreatedAt).HasColumnName("created_at");
        builder.Property(d => d.UpdatedAt).HasColumnName("updated_at");

        builder.Property(d => d.Version).HasColumnName("version").IsConcurrencyToken();
    }
}
