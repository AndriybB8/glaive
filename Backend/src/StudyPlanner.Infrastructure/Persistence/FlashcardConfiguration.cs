using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Infrastructure.Persistence;

internal sealed class FlashcardConfiguration : IEntityTypeConfiguration<Flashcard>
{
    public void Configure(EntityTypeBuilder<Flashcard> builder)
    {
        builder.ToTable("flashcards");

        builder.HasKey(f => f.Id).HasName("pk_flashcards");
        builder.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(f => f.DeckId).HasColumnName("deck_id");
        builder.HasOne<FlashcardDeck>()
            .WithMany()
            .HasForeignKey(f => f.DeckId)
            .HasConstraintName("fk_flashcards_flashcard_decks_deck_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(f => f.DeckId).HasDatabaseName("ix_flashcards_deck_id");

        builder.Property(f => f.Question).HasColumnName("question").HasMaxLength(Flashcard.QuestionMaxLength).IsRequired();
        builder.Property(f => f.Answer).HasColumnName("answer").HasMaxLength(Flashcard.AnswerMaxLength).IsRequired();

        builder.Property(f => f.CreatedAt).HasColumnName("created_at");
        builder.Property(f => f.UpdatedAt).HasColumnName("updated_at");

        builder.Property(f => f.Version).HasColumnName("version").IsConcurrencyToken();
    }
}
