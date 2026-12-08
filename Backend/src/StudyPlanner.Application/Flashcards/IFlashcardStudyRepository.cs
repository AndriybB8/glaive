using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Application.Flashcards;

/// <summary>Fiszka ze stanem powtórek; <see cref="State"/> = null – fiszka nowa (jeszcze bez odpowiedzi).</summary>
public sealed record StudyCard(Flashcard Flashcard, FlashcardReviewState? State);

/// <summary>Termin powtórki jednej fiszki – do liczników na liście talii; <see cref="DueAt"/> = null – fiszka nowa.</summary>
public sealed record DeckCardDueDate(Guid DeckId, DateTime? DueAt);

/// <summary>
/// Dane trybu nauki: stan powtórek i historia odpowiedzi. Fiszki tylko odczytuje – talie i fiszki obsługuje
/// <see cref="IFlashcardDeckRepository"/> i <see cref="IFlashcardRepository"/> (generowanie fiszek).
/// Dostęp: talia należy do jednego właściciela, cudza talia i fiszka to brak zasobu.
/// </summary>
public interface IFlashcardStudyRepository
{
    /// <summary>Terminy powtórek wszystkich fiszek z talii użytkownika – bez treści fiszek.</summary>
    Task<IReadOnlyList<DeckCardDueDate>> GetDueDatesAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Wszystkie fiszki talii ze stanem powtórek – tylko do odczytu.</summary>
    Task<IReadOnlyList<StudyCard>> GetCardsAsync(Guid deckId, CancellationToken cancellationToken);

    /// <summary>Liczba odpowiedzi na fiszki talii od <paramref name="sinceUtc"/> (włącznie).</summary>
    Task<int> CountReviewsSinceAsync(Guid deckId, DateTime sinceUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Fiszka z talii użytkownika razem ze stanem. Stan jest śledzony – serwis go zmienia i zapisuje przez <see cref="SaveReviewAsync"/>.
    /// </summary>
    Task<StudyCard?> GetCardForReviewAsync(Guid flashcardId, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Zapisuje stan (nowy albo zmieniony) i wpis historii w jednej transakcji. Rzuca <see cref="FlashcardReviewConflictException"/>,
    /// gdy w międzyczasie fiszkę oceniono w innej karcie (konflikt wersji albo drugi pierwszy stan).
    /// </summary>
    Task SaveReviewAsync(FlashcardReviewState state, bool isNewState, FlashcardReview review, CancellationToken cancellationToken);
}

public sealed class FlashcardReviewConflictException() : Exception("Fiszkę właśnie oceniono w innej karcie.");
