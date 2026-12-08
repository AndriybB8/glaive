using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Application.Flashcards;

public interface IFlashcardRepository
{
    Task<IReadOnlyList<Flashcard>> GetByDeckAsync(Guid deckId, CancellationToken cancellationToken);
    Task<Flashcard?> GetByIdAsync(Guid id, Guid deckId, CancellationToken cancellationToken);
    Task AddRangeAsync(IReadOnlyList<Flashcard> flashcards, CancellationToken cancellationToken);
    Task UpdateAsync(Flashcard flashcard, CancellationToken cancellationToken);
    Task DeleteAsync(Flashcard flashcard, CancellationToken cancellationToken);
}
