using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyPlanner.Application.Flashcards;
using StudyPlanner.Domain.Flashcards;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Flashcards;

public sealed class EfFlashcardStudyRepository(AppDbContext db) : IFlashcardStudyRepository
{
    public Task<FlashcardDeck?> GetDeckAsync(Guid deckId, Guid ownerId, CancellationToken cancellationToken) =>
        db.FlashcardDecks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == deckId && d.OwnerId == ownerId, cancellationToken);

    public async Task<IReadOnlyList<FlashcardDeck>> GetDecksAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.FlashcardDecks.AsNoTracking().Where(d => d.OwnerId == ownerId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DeckCardDueDate>> GetDueDatesAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await (
                from flashcard in db.Flashcards.AsNoTracking()
                join deck in db.FlashcardDecks.AsNoTracking() on flashcard.DeckId equals deck.Id
                where deck.OwnerId == ownerId
                join state in db.FlashcardReviewStates.AsNoTracking() on flashcard.Id equals state.FlashcardId into states
                from state in states.DefaultIfEmpty()
                select new DeckCardDueDate(flashcard.DeckId, state == null ? null : state.DueAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StudyCard>> GetCardsAsync(Guid deckId, CancellationToken cancellationToken)
    {
        var rows = await (
                from flashcard in db.Flashcards.AsNoTracking()
                where flashcard.DeckId == deckId
                join state in db.FlashcardReviewStates.AsNoTracking() on flashcard.Id equals state.FlashcardId into states
                from state in states.DefaultIfEmpty()
                select new { Flashcard = flashcard, State = state })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new StudyCard(r.Flashcard, r.State)).ToList();
    }

    public Task<int> CountReviewsSinceAsync(Guid deckId, DateTime sinceUtc, CancellationToken cancellationToken) =>
        db.FlashcardReviews.CountAsync(
            r => r.ReviewedAt >= sinceUtc && db.Flashcards.Any(f => f.Id == r.FlashcardId && f.DeckId == deckId),
            cancellationToken);

    public async Task<StudyCard?> GetCardForReviewAsync(Guid flashcardId, Guid ownerId, CancellationToken cancellationToken)
    {
        var flashcard = await db.Flashcards
            .AsNoTracking()
            .Where(f => f.Id == flashcardId && db.FlashcardDecks.Any(d => d.Id == f.DeckId && d.OwnerId == ownerId))
            .FirstOrDefaultAsync(cancellationToken);

        if (flashcard is null)
        {
            return null;
        }

        // Śledzony – serwis go zmienia, a SaveReviewAsync zapisuje z kontrolą wersji.
        var state = await db.FlashcardReviewStates.FirstOrDefaultAsync(s => s.FlashcardId == flashcardId, cancellationToken);

        return new StudyCard(flashcard, state);
    }

    public async Task SaveReviewAsync(
        FlashcardReviewState state,
        bool isNewState,
        FlashcardReview review,
        CancellationToken cancellationToken)
    {
        if (isNewState)
        {
            db.FlashcardReviewStates.Add(state);
        }

        db.FlashcardReviews.Add(review);

        try
        {
            // Jeden SaveChanges = jedna transakcja: stan i wpis historii zapisują się razem albo wcale.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Druga karta zmieniła stan po naszym odczycie (inna wersja).
            throw Conflict();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Druga karta zapisała pierwszą odpowiedź na tę fiszkę (klucz główny flashcard_id).
            throw Conflict();
        }
    }

    private FlashcardReviewConflictException Conflict()
    {
        // Zapominamy odrzucone zmiany, żeby ponowna próba odczytała stan zapisany przez drugą kartę.
        db.ChangeTracker.Clear();
        return new FlashcardReviewConflictException();
    }
}
