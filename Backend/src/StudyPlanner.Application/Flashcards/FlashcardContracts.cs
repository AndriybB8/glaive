using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Application.Flashcards;

public sealed record FlashcardDto(Guid Id, string Question, string Answer, DateTime CreatedAt, DateTime UpdatedAt, int Version)
{
    public static FlashcardDto From(Flashcard flashcard) =>
        new(flashcard.Id, flashcard.Question, flashcard.Answer, flashcard.CreatedAt, flashcard.UpdatedAt, flashcard.Version);
}

public sealed record FlashcardDeckDto(Guid Id, string Name, DateTime CreatedAt, int Version)
{
    public static FlashcardDeckDto From(FlashcardDeck deck) =>
        new(deck.Id, deck.Name, deck.CreatedAt, deck.Version);
}

public sealed record FlashcardDeckWithCardsDto(FlashcardDeckDto Deck, IReadOnlyList<FlashcardDto> Flashcards);

public sealed record UpdateFlashcardRequest(string? Question, string? Answer, int Version);
