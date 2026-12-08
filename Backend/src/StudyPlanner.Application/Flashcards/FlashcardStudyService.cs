using StudyPlanner.Application.Common;
using StudyPlanner.Domain.Calendar;
using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Application.Flashcards;

/// <summary>
/// Tryb nauki: kolejka fiszek na dziś i zapis odpowiedzi „wiem” / „nie wiem” z wyznaczeniem następnej powtórki (SM-2).
/// Każda odpowiedź trafia do historii.
/// </summary>
public sealed class FlashcardStudyService(
    IFlashcardStudyRepository repository,
    IFlashcardDeckRepository decks,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Ile razy zapisać odpowiedź, gdy fiszkę równocześnie oceniono w innej karcie. W przeciwieństwie do edycji
    /// (zadań, notatek) nie odsyłamy od razu konfliktu: dwie odpowiedzi to dwa prawdziwe zdarzenia, nie nadpisujące się zmiany.
    /// </summary>
    private const int MaxSaveAttempts = 2;

    private static readonly FlashcardStudyError DeckNotFound = new(FlashcardStudyErrorType.NotFound, "Nie znaleziono talii.");
    private static readonly FlashcardStudyError CardNotFound = new(FlashcardStudyErrorType.NotFound, "Nie znaleziono fiszki.");

    private static readonly FlashcardStudyError ReviewConflict = new(
        FlashcardStudyErrorType.Conflict, "Fiszkę w międzyczasie oceniono w innym miejscu. Odśwież sesję nauki i odpowiedz ponownie.");

    /// <summary>
    /// Sesja nauki na dziś. „Dziś” liczymy w strefie użytkownika – fiszka z terminem jutro o 8:00
    /// nie pojawi się dziś wieczorem, a z terminem dziś o 23:00 – już rano.
    /// </summary>
    public async Task<FlashcardStudyResult<FlashcardStudyDto>> GetStudyAsync(
        Guid deckId,
        string? timeZone,
        CancellationToken cancellationToken)
    {
        if (ValidateTimeZone(timeZone, out var zone) is { } error)
        {
            return FlashcardStudyResult<FlashcardStudyDto>.Failure(error);
        }

        var deck = await decks.GetByIdAsync(deckId, currentUser.UserId, cancellationToken);
        if (deck is null)
        {
            return FlashcardStudyResult<FlashcardStudyDto>.Failure(DeckNotFound);
        }

        var todayWindow = TodayIn(zone);

        var cards = await repository.GetCardsAsync(deck.Id, cancellationToken);
        var reviewedToday = await repository.CountReviewsSinceAsync(deck.Id, todayWindow.FromUtc, cancellationToken);

        var due = new List<(Flashcard Flashcard, FlashcardReviewState State)>();
        var fresh = new List<Flashcard>();
        DateTime? nextDueAt = null;

        foreach (var (flashcard, state) in cards)
        {
            if (state is null)
            {
                fresh.Add(flashcard);
            }
            else if (state.DueAt < todayWindow.ToUtc)
            {
                due.Add((flashcard, state));
            }
            else if (nextDueAt is null || state.DueAt < nextDueAt)
            {
                nextDueAt = state.DueAt;
            }
        }

        var dueInOrder = due
            .OrderBy(c => c.State.DueAt)
            .ThenBy(c => c.Flashcard.CreatedAt)
            .ThenBy(c => c.Flashcard.Id)
            .ToList();

        // Jak w SM-2: fiszki z odpowiedzią „nie wiem” (odstęp 0) powtarzamy na końcu sesji, a nie zaraz po odpowiedzi.
        var queue = dueInOrder.Where(c => c.State.IntervalDays > 0).Select(c => ToCardDto(c.Flashcard, c.State))
            .Concat(fresh.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id).Select(f => ToCardDto(f, null)))
            .Concat(dueInOrder.Where(c => c.State.IntervalDays == 0).Select(c => ToCardDto(c.Flashcard, c.State)))
            .ToList();

        return FlashcardStudyResult<FlashcardStudyDto>.Success(new FlashcardStudyDto(
            deck.Id, deck.Name, cards.Count, fresh.Count, due.Count, reviewedToday, nextDueAt, queue));
    }

    /// <summary>
    /// Talie użytkownika z licznikami na dziś – do wyboru talii w trybie nauki. Talie tworzy generowanie fiszek
    /// (<see cref="FlashcardService"/>); tu tylko je odczytujemy, w tej samej kolejności co GET api/flashcard-decks (od najnowszych).
    /// </summary>
    public async Task<FlashcardStudyResult<IReadOnlyList<FlashcardDeckStudySummaryDto>>> GetDecksAsync(
        string? timeZone,
        CancellationToken cancellationToken)
    {
        if (ValidateTimeZone(timeZone, out var zone) is { } error)
        {
            return FlashcardStudyResult<IReadOnlyList<FlashcardDeckStudySummaryDto>>.Failure(error);
        }

        var todayWindow = TodayIn(zone);
        var ownDecks = await decks.GetByOwnerAsync(currentUser.UserId, cancellationToken);
        var dueDatesByDeck = (await repository.GetDueDatesAsync(currentUser.UserId, cancellationToken)).ToLookup(c => c.DeckId);

        IReadOnlyList<FlashcardDeckStudySummaryDto> summaries = ownDecks
            .OrderByDescending(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Select(deck =>
            {
                var dueDates = dueDatesByDeck[deck.Id].Select(c => c.DueAt).ToList();
                var scheduled = dueDates.OfType<DateTime>().ToList();

                return new FlashcardDeckStudySummaryDto(
                    deck.Id,
                    deck.Name,
                    deck.UploadedFileId,
                    TotalCount: dueDates.Count,
                    NewCount: dueDates.Count(d => d is null),
                    DueCount: scheduled.Count(d => d < todayWindow.ToUtc),
                    NextDueAt: scheduled.Where(d => d >= todayWindow.ToUtc).Select(d => (DateTime?)d).Min());
            })
            .ToList();

        return FlashcardStudyResult<IReadOnlyList<FlashcardDeckStudySummaryDto>>.Success(summaries);
    }

    /// <summary>Zapisuje odpowiedź i wyznacza następną powtórkę.</summary>
    public async Task<FlashcardStudyResult<FlashcardReviewResultDto>> ReviewAsync(
        Guid flashcardId,
        RecordFlashcardReviewRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Known is not { } known)
        {
            return FlashcardStudyResult<FlashcardReviewResultDto>.Failure(
                new FlashcardStudyError(FlashcardStudyErrorType.Validation, "Podaj odpowiedź: known = true („wiem”) albo false („nie wiem”)."));
        }

        for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++)
        {
            // Przy ponownej próbie czytamy stan od nowa – liczy się też odpowiedź zapisana przez drugą kartę.
            var card = await repository.GetCardForReviewAsync(flashcardId, currentUser.UserId, cancellationToken);
            if (card is null)
            {
                return FlashcardStudyResult<FlashcardReviewResultDto>.Failure(CardNotFound);
            }

            var now = UtcNow();
            var next = FlashcardScheduler.Next(card.State, known, now);

            var isNewState = card.State is null;
            var state = card.State
                ?? FlashcardReviewState.Create(card.Flashcard.Id, next.Repetitions, next.IntervalDays, next.EaseFactor, next.DueAt, now);

            if (!isNewState)
            {
                state.Reschedule(next.Repetitions, next.IntervalDays, next.EaseFactor, next.DueAt, now);
            }

            var review = FlashcardReview.Create(card.Flashcard.Id, known, next.IntervalDays, next.EaseFactor, now);

            try
            {
                await repository.SaveReviewAsync(state, isNewState, review, cancellationToken);

                return FlashcardStudyResult<FlashcardReviewResultDto>.Success(new FlashcardReviewResultDto(
                    state.FlashcardId, known, state.Repetitions, state.IntervalDays, state.EaseFactor, state.DueAt));
            }
            catch (FlashcardReviewConflictException)
            {
                // Inna karta zapisała odpowiedź w tym samym momencie – kolejna próba policzy od jej wyniku.
            }
        }

        return FlashcardStudyResult<FlashcardReviewResultDto>.Failure(ReviewConflict);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Dzisiejszy dzień w strefie użytkownika. Do powtórki dziś jest fiszka z terminem przed <see cref="CalendarWindow.ToUtc"/>
    /// (północ po dzisiejszym dniu), a dzisiejsze odpowiedzi liczymy od <see cref="CalendarWindow.FromUtc"/>.
    /// </summary>
    private CalendarWindow TodayIn(TimeZoneInfo zone)
    {
        var today = CalendarTimeZones.ToLocalDate(UtcNow(), zone);
        return CalendarWindow.For(today, today, zone);
    }

    private static StudyCardDto ToCardDto(Flashcard flashcard, FlashcardReviewState? state) =>
        new(flashcard.Id, flashcard.Question, flashcard.Answer, state is null, state?.DueAt);

    /// <summary>Strefa IANA z przeglądarki (jak w kalendarzu i statystykach); null – strefa poprawna.</summary>
    private static FlashcardStudyError? ValidateTimeZone(string? timeZone, out TimeZoneInfo zone)
    {
        zone = TimeZoneInfo.Utc;
        var timeZoneId = timeZone?.Trim();

        if (string.IsNullOrEmpty(timeZoneId))
        {
            return new FlashcardStudyError(FlashcardStudyErrorType.Validation, "Podaj strefę czasową, np. Europe/Warsaw.");
        }

        if (!CalendarEvent.IsValidTimeZone(timeZoneId))
        {
            return new FlashcardStudyError(
                FlashcardStudyErrorType.Validation, "Nieznana strefa czasowa – podaj identyfikator IANA, np. Europe/Warsaw.");
        }

        zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        return null;
    }
}
