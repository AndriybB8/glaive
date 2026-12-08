using StudyPlanner.Application.Common;
using StudyPlanner.Application.Files;
using StudyPlanner.Application.TextExtraction;
using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Application.Flashcards;

public sealed class FlashcardService(
    IFlashcardDeckRepository decks,
    IFlashcardRepository flashcards,
    IFlashcardGenerationAttemptRepository attempts,
    IUploadedFileRepository files,
    IFileStorage storage,
    TextExtractorResolver extractors,
    IFlashcardGenerator generator,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    private const int DailyLimit = 3;

    private static readonly FlashcardError FileNotFound = new(FlashcardErrorType.NotFound, "Nie znaleziono pliku.");
    private static readonly FlashcardError DeckNotFound = new(FlashcardErrorType.NotFound, "Nie znaleziono talii.");
    private static readonly FlashcardError CardNotFound = new(FlashcardErrorType.NotFound, "Nie znaleziono fiszki.");
    private static readonly FlashcardError DailyLimitReached =
        new(FlashcardErrorType.DailyLimitReached, $"Osiągnięto dzienny limit {DailyLimit} generowań fiszek.");

    public async Task<IReadOnlyList<FlashcardDeckDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var found = await decks.GetByOwnerAsync(currentUser.UserId, cancellationToken);
        return found.OrderByDescending(d => d.CreatedAt).Select(FlashcardDeckDto.From).ToList();
    }

    public async Task<FlashcardResult<FlashcardDeckWithCardsDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var deck = await decks.GetByIdAsync(id, currentUser.UserId, cancellationToken);
        if (deck is null)
        {
            return FlashcardResult<FlashcardDeckWithCardsDto>.Failure(DeckNotFound);
        }

        var cards = await flashcards.GetByDeckAsync(deck.Id, cancellationToken);
        var dto = new FlashcardDeckWithCardsDto(FlashcardDeckDto.From(deck), cards.Select(FlashcardDto.From).ToList());

        return FlashcardResult<FlashcardDeckWithCardsDto>.Success(dto);
    }

    public async Task<FlashcardResult<FlashcardDeckWithCardsDto>> GenerateAsync(Guid fileId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (await attempts.CountTodayAsync(currentUser.UserId, today, cancellationToken) >= DailyLimit)
        {
            return FlashcardResult<FlashcardDeckWithCardsDto>.Failure(DailyLimitReached);
        }

        var file = await files.GetByIdAsync(fileId, currentUser.UserId, cancellationToken);
        if (file is null)
        {
            return FlashcardResult<FlashcardDeckWithCardsDto>.Failure(FileNotFound);
        }

        await attempts.AddAsync(FlashcardGenerationAttempt.Create(currentUser.UserId, timeProvider.GetUtcNow().UtcDateTime), cancellationToken);

        var extractor = extractors.Resolve(file.ContentType);
        await using var content = await storage.OpenReadAsync(file.StoragePath, cancellationToken);
        var text = await extractor.ExtractAsync(content, cancellationToken);

        IReadOnlyList<GeneratedFlashcard> generated;
        try
        {
            generated = await generator.GenerateAsync(text, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return FlashcardResult<FlashcardDeckWithCardsDto>.Failure(
                new FlashcardError(FlashcardErrorType.GenerationFailed,
                    "Nie udało się wygenerować fiszek. Spróbuj ponownie później.")
            );
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var deck = FlashcardDeck.Create(currentUser.UserId, file.Id, file.FileName, utcNow);
        await decks.AddAsync(deck, cancellationToken);

        var cards = generated.Select(g => Flashcard.Create(deck.Id, g.Question, g.Answer, utcNow)).ToList();
        await flashcards.AddRangeAsync(cards, cancellationToken);

        var dto = new FlashcardDeckWithCardsDto(FlashcardDeckDto.From(deck), cards.Select(FlashcardDto.From).ToList());
        return FlashcardResult<FlashcardDeckWithCardsDto>.Success(dto);
    }

    public async Task<FlashcardResult<FlashcardDto>> UpdateCardAsync(Guid deckId, Guid cardId, UpdateFlashcardRequest request, CancellationToken cancellationToken)
    {
        var deck = await decks.GetByIdAsync(deckId, currentUser.UserId, cancellationToken);
        if (deck is null)
        {
            return FlashcardResult<FlashcardDto>.Failure(DeckNotFound);
        }

        var question = request.Question?.Trim() ?? string.Empty;
        var answer = request.Answer?.Trim() ?? string.Empty;

        if (question.Length == 0 || answer.Length == 0)
        {
            return FlashcardResult<FlashcardDto>.Failure(new FlashcardError(FlashcardErrorType.Validation, "Pytanie i odpowiedź nie mogą być puste."));
        }

        var card = await flashcards.GetByIdAsync(cardId, deckId, cancellationToken);
        if (card is null)
        {
            return FlashcardResult<FlashcardDto>.Failure(CardNotFound);
        }

        if (card.Version != request.Version)
        {
            return FlashcardResult<FlashcardDto>.Failure(new FlashcardError(FlashcardErrorType.Conflict, "Fiszka została w międzyczasie zmieniona w innym miejscu."));
        }

        card.Update(question, answer, timeProvider.GetUtcNow().UtcDateTime);
        await flashcards.UpdateAsync(card, cancellationToken);

        return FlashcardResult<FlashcardDto>.Success(FlashcardDto.From(card));
    }

    public async Task<FlashcardResult<bool>> DeleteCardAsync(Guid deckId, Guid cardId, CancellationToken cancellationToken)
    {
        if (await decks.GetByIdAsync(deckId, currentUser.UserId, cancellationToken) is null)
        {
            return FlashcardResult<bool>.Failure(DeckNotFound);
        }

        var card = await flashcards.GetByIdAsync(cardId, deckId, cancellationToken);
        if (card is null)
        {
            return FlashcardResult<bool>.Failure(CardNotFound);
        }

        await flashcards.DeleteAsync(card, cancellationToken);
        return FlashcardResult<bool>.Success(true);
    }

    public async Task<FlashcardResult<bool>> DeleteDeckAsync(Guid id, CancellationToken cancellationToken)
    {
        var deck = await decks.GetByIdAsync(id, currentUser.UserId, cancellationToken);
        if (deck is null)
        {
            return FlashcardResult<bool>.Failure(DeckNotFound);
        }

        await decks.DeleteAsync(deck, cancellationToken);
        return FlashcardResult<bool>.Success(true);
    }
}
