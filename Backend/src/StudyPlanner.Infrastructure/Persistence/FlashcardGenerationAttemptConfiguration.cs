using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Flashcards;
using StudyPlanner.Domain.Users;

namespace StudyPlanner.Infrastructure.Persistence;

internal sealed class FlashcardGenerationAttemptConfiguration : IEntityTypeConfiguration<FlashcardGenerationAttempt>
{
    public void Configure(EntityTypeBuilder<FlashcardGenerationAttempt> builder)
    {
        builder.ToTable("flashcard_generation_attempts");

        builder.HasKey(a => a.Id).HasName("pk_flashcard_generation_attempts");
        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(a => a.UserId).HasColumnName("user_id");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .HasConstraintName("fk_flashcard_generation_attempts_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.UserId, a.CreatedAt }).HasDatabaseName("ix_flashcard_generation_attempts_user_id_created_at");

        builder.Property(a => a.CreatedAt).HasColumnName("created_at");
    }
}
