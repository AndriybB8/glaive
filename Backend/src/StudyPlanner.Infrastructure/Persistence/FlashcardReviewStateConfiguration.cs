using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Infrastructure.Persistence;

/// <summary>
/// Tabela flashcard_review_states – stan powtórek fiszki (SM-2) i termin następnej powtórki. Jeden wiersz na fiszkę,
/// więc kluczem głównym jest flashcard_id. Wiersz powstaje przy pierwszej odpowiedzi – fiszka bez wiersza jest nowa.
/// Usunięcie fiszki (także talii) usuwa jej stan.
/// </summary>
internal sealed class FlashcardReviewStateConfiguration : IEntityTypeConfiguration<FlashcardReviewState>
{
    public void Configure(EntityTypeBuilder<FlashcardReviewState> builder)
    {
        builder.ToTable("flashcard_review_states", table =>
        {
            // Te same zakresy, które sprawdza encja – zabezpieczenie przed zapisem z pominięciem aplikacji.
            table.HasCheckConstraint("ck_flashcard_review_states_repetitions", "repetitions >= 0");
            table.HasCheckConstraint(
                "ck_flashcard_review_states_interval_days",
                $"interval_days BETWEEN 0 AND {FlashcardReviewState.MaxIntervalDays}");
            table.HasCheckConstraint(
                "ck_flashcard_review_states_ease_factor",
                $"ease_factor >= {FlashcardReviewState.MinEaseFactor.ToString(CultureInfo.InvariantCulture)}");
            table.HasCheckConstraint("ck_flashcard_review_states_due_at", "due_at >= last_reviewed_at");
        });

        builder.HasKey(s => s.FlashcardId).HasName("pk_flashcard_review_states");

        builder.Property(s => s.FlashcardId).HasColumnName("flashcard_id").ValueGeneratedNever();
        builder.HasOne<Flashcard>()
            .WithOne()
            .HasForeignKey<FlashcardReviewState>(s => s.FlashcardId)
            .HasConstraintName("fk_flashcard_review_states_flashcards_flashcard_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(s => s.Repetitions).HasColumnName("repetitions");
        builder.Property(s => s.IntervalDays).HasColumnName("interval_days");
        builder.Property(s => s.EaseFactor).HasColumnName("ease_factor");

        builder.Property(s => s.DueAt).HasColumnName("due_at");
        builder.Property(s => s.LastReviewedAt).HasColumnName("last_reviewed_at");

        builder.Property(s => s.CreatedAt).HasColumnName("created_at");
        builder.Property(s => s.UpdatedAt).HasColumnName("updated_at");

        builder.Property(s => s.Version).HasColumnName("version").IsConcurrencyToken();
    }
}
