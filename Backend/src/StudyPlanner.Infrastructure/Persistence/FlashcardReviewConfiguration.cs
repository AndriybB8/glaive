using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Infrastructure.Persistence;

/// <summary>
/// Tabela flashcard_reviews – historia odpowiedzi w trybie nauki („wiem” / „nie wiem”).
/// Usunięcie fiszki (także talii) usuwa jej historię.
/// </summary>
internal sealed class FlashcardReviewConfiguration : IEntityTypeConfiguration<FlashcardReview>
{
    public void Configure(EntityTypeBuilder<FlashcardReview> builder)
    {
        builder.ToTable("flashcard_reviews", table =>
        {
            table.HasCheckConstraint(
                "ck_flashcard_reviews_interval_days",
                $"interval_days BETWEEN 0 AND {FlashcardReviewState.MaxIntervalDays}");
            table.HasCheckConstraint(
                "ck_flashcard_reviews_ease_factor",
                $"ease_factor >= {FlashcardReviewState.MinEaseFactor.ToString(CultureInfo.InvariantCulture)}");
        });

        builder.HasKey(r => r.Id).HasName("pk_flashcard_reviews");
        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(r => r.FlashcardId).HasColumnName("flashcard_id");
        builder.HasOne<Flashcard>()
            .WithMany()
            .HasForeignKey(r => r.FlashcardId)
            .HasConstraintName("fk_flashcard_reviews_flashcards_flashcard_id")
            .OnDelete(DeleteBehavior.Cascade);

        // Historia fiszki od najnowszych.
        builder.HasIndex(r => new { r.FlashcardId, r.ReviewedAt }).HasDatabaseName("ix_flashcard_reviews_flashcard_id_reviewed_at");

        builder.Property(r => r.Known).HasColumnName("known");
        builder.Property(r => r.ReviewedAt).HasColumnName("reviewed_at");
        builder.Property(r => r.IntervalDays).HasColumnName("interval_days");
        builder.Property(r => r.EaseFactor).HasColumnName("ease_factor");
    }
}
