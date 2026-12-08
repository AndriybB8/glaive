using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Application.Flashcards;

public interface IFlashcardDeckRepository
{
    Task<IReadOnlyList<FlashcardDeck>> GetByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);
    Task<FlashcardDeck?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);
    Task AddAsync(FlashcardDeck deck, CancellationToken cancellationToken);
    Task DeleteAsync(FlashcardDeck deck, CancellationToken cancellationToken);
}
