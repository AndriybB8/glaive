using Microsoft.EntityFrameworkCore;
using StudyPlanner.Application.Flashcards;
using StudyPlanner.Domain.Flashcards;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Flashcards;

public sealed class EfFlashcardDeckRepository(AppDbContext db) : IFlashcardDeckRepository
{
    public async Task<IReadOnlyList<FlashcardDeck>> GetByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.FlashcardDecks.AsNoTracking().Where(d => d.OwnerId == ownerId).ToListAsync(cancellationToken);

    public Task<FlashcardDeck?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        db.FlashcardDecks.FirstOrDefaultAsync(d => d.Id == id && d.OwnerId == ownerId, cancellationToken);

    public async Task AddAsync(FlashcardDeck deck, CancellationToken cancellationToken)
    {
        db.FlashcardDecks.Add(deck);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(FlashcardDeck deck, CancellationToken cancellationToken)
    {
        db.FlashcardDecks.Remove(deck);
        await db.SaveChangesAsync(cancellationToken);
    }
}
