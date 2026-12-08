using Microsoft.EntityFrameworkCore;
using StudyPlanner.Application.Flashcards;
using StudyPlanner.Domain.Flashcards;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Flashcards;

public sealed class EfFlashcardRepository(AppDbContext db) : IFlashcardRepository
{
    public async Task<IReadOnlyList<Flashcard>> GetByDeckAsync(Guid deckId, CancellationToken cancellationToken) =>
        await db.Flashcards.AsNoTracking().Where(f => f.DeckId == deckId).ToListAsync(cancellationToken);

    public Task<Flashcard?> GetByIdAsync(Guid id, Guid deckId, CancellationToken cancellationToken) =>
        db.Flashcards.FirstOrDefaultAsync(f => f.Id == id && f.DeckId == deckId, cancellationToken);

    public async Task AddRangeAsync(IReadOnlyList<Flashcard> flashcards, CancellationToken cancellationToken)
    {
        db.Flashcards.AddRange(flashcards);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Flashcard flashcard, CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(Flashcard flashcard, CancellationToken cancellationToken)
    {
        db.Flashcards.Remove(flashcard);
        await db.SaveChangesAsync(cancellationToken);
    }
}
