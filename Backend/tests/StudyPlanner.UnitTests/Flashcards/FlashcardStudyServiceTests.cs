using StudyPlanner.Application.Common;
using StudyPlanner.Application.Flashcards;
using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.UnitTests.Flashcards;

public class FlashcardStudyServiceTests
{
    private const string Warsaw = "Europe/Warsaw";

    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    // 19:00 w Warszawie (UTC+1): dzień lokalny trwa od 7.12 23:00 UTC do 8.12 23:00 UTC.
    private static readonly DateTime Now = new(2026, 12, 8, 18, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LocalMidnight = new(2026, 12, 7, 23, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime EndOfLocalDay = new(2026, 12, 8, 23, 0, 0, DateTimeKind.Utc);

    private readonly FakeStudyRepository _repository = new();
    private readonly FlashcardStudyService _service;
    private readonly FlashcardDeck _deck;

    public FlashcardStudyServiceTests()
    {
        _service = new FlashcardStudyService(
            _repository, new FakeDeckRepository(_repository.Decks), new TestUser(OwnerId), new FixedTimeProvider(new DateTimeOffset(Now)));
        _deck = AddDeck(OwnerId);
    }

    private FlashcardDeck AddDeck(Guid ownerId, string name = "Bazy danych", int createdDaysAgo = 30)
    {
        var deck = FlashcardDeck.Create(ownerId, Guid.NewGuid(), name, Now.AddDays(-createdDaysAgo));
        _repository.Decks.Add(deck);
        return deck;
    }

    private Flashcard AddCard(FlashcardDeck? deck = null, string question = "Co to jest 3NF?", int createdDaysAgo = 10)
    {
        var card = Flashcard.Create((deck ?? _deck).Id, question, "Odpowiedź", Now.AddDays(-createdDaysAgo));
        _repository.Cards.Add(card);
        return card;
    }

    /// <summary>Stan po odpowiedzi udzielonej <paramref name="reviewedAt"/> z terminem <paramref name="dueAt"/>.</summary>
    private FlashcardReviewState AddState(Flashcard card, DateTime dueAt, DateTime? reviewedAt = null, int repetitions = 1, int intervalDays = 1)
    {
        var state = FlashcardReviewState.Create(card.Id, repetitions, intervalDays, 2.5, dueAt, reviewedAt ?? dueAt.AddDays(-intervalDays));
        _repository.States.Add(state);
        return state;
    }

    private async Task<FlashcardStudyDto> StudyAsync()
    {
        var result = await _service.GetStudyAsync(_deck.Id, Warsaw, CancellationToken.None);
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value!;
    }

    private Task<FlashcardStudyResult<FlashcardReviewResultDto>> ReviewAsync(Flashcard card, bool? known) =>
        _service.ReviewAsync(card.Id, new RecordFlashcardReviewRequest(known), CancellationToken.None);

    [Fact]
    public async Task GetStudy_QueuesDueCardsFirstThenNewOnes()
    {
        var newer = AddCard(question: "nowa 2", createdDaysAgo: 1);
        var older = AddCard(question: "nowa 1", createdDaysAgo: 5);
        var overdue = AddState(AddCard(question: "zaległa"), dueAt: Now.AddDays(-1), reviewedAt: Now.AddDays(-2)).FlashcardId;
        var tonight = AddState(AddCard(question: "dziś 23:30"), dueAt: EndOfLocalDay.AddMinutes(-30), reviewedAt: Now.AddDays(-1)).FlashcardId;
        AddState(AddCard(question: "jutro rano"), dueAt: EndOfLocalDay.AddHours(9), reviewedAt: Now.AddHours(-1));
        AddState(AddCard(question: "za tydzień"), dueAt: Now.AddDays(7), reviewedAt: Now.AddHours(-1), intervalDays: 7);
        AddCard(AddDeck(OwnerId), "inna talia");

        var study = await StudyAsync();

        Assert.Equal([overdue, tonight, older.Id, newer.Id], study.Cards.Select(c => c.Id));
        Assert.Equal([false, false, true, true], study.Cards.Select(c => c.IsNew));
        Assert.Null(study.Cards[2].DueAt);
        Assert.Equal(6, study.TotalCount);
        Assert.Equal(2, study.NewCount);
        Assert.Equal(2, study.DueCount);
        Assert.Equal(EndOfLocalDay.AddHours(9), study.NextDueAt);
        Assert.Equal("Bazy danych", study.DeckName);
    }

    [Fact]
    public async Task GetStudy_AllDone_ReturnsEmptyQueueWithNextDate()
    {
        AddState(AddCard(), dueAt: Now.AddDays(6), reviewedAt: Now.AddHours(-1), intervalDays: 6);

        var study = await StudyAsync();

        Assert.Empty(study.Cards);
        Assert.Equal(Now.AddDays(6), study.NextDueAt);
    }

    [Fact]
    public async Task GetStudy_CountsTodaysReviewsFromLocalMidnight()
    {
        var card = AddCard();
        _repository.Reviews.Add(FlashcardReview.Create(card.Id, true, 1, 2.5, LocalMidnight.AddMinutes(-1)));
        _repository.Reviews.Add(FlashcardReview.Create(card.Id, true, 6, 2.5, LocalMidnight.AddMinutes(1)));
        _repository.Reviews.Add(FlashcardReview.Create(card.Id, false, 0, 2.18, Now));

        var study = await StudyAsync();

        Assert.Equal(2, study.ReviewedTodayCount);
    }

    [Fact]
    public async Task GetStudy_DeckOfAnotherUser_IsNotFound()
    {
        var foreign = AddDeck(OtherUserId);

        var result = await _service.GetStudyAsync(foreign.Id, Warsaw, CancellationToken.None);

        Assert.Equal(FlashcardStudyErrorType.NotFound, result.Error!.Type);
    }

    [Theory]
    [InlineData(null, "Podaj strefę czasową, np. Europe/Warsaw.")]
    [InlineData("  ", "Podaj strefę czasową, np. Europe/Warsaw.")]
    [InlineData("Mars/Olympus", "Nieznana strefa czasowa – podaj identyfikator IANA, np. Europe/Warsaw.")]
    public async Task GetStudy_RequiresValidTimeZone(string? timeZone, string message)
    {
        var result = await _service.GetStudyAsync(_deck.Id, timeZone, CancellationToken.None);

        Assert.Equal(FlashcardStudyErrorType.Validation, result.Error!.Type);
        Assert.Equal(message, result.Error.Message);
    }

    [Fact]
    public async Task GetDecks_ReturnsOwnDecksNewestFirstWithTodaysCounters()
    {
        // Bazy danych (z konstruktora) powstała 30 dni temu.
        var networks = AddDeck(OwnerId, "Sieci", createdDaysAgo: 20);
        var algebra = AddDeck(OwnerId, "Algebra", createdDaysAgo: 10);
        AddDeck(OtherUserId, "Cudza talia", createdDaysAgo: 1);

        // Bazy danych (z konstruktora): nowa, zaległa, na dziś 23:30, jutro rano, za tydzień.
        AddCard();
        AddState(AddCard(), dueAt: Now.AddDays(-1), reviewedAt: Now.AddDays(-2));
        AddState(AddCard(), dueAt: EndOfLocalDay.AddMinutes(-30), reviewedAt: Now.AddDays(-1));
        AddState(AddCard(), dueAt: EndOfLocalDay.AddHours(9), reviewedAt: Now.AddHours(-1));
        AddState(AddCard(), dueAt: Now.AddDays(7), reviewedAt: Now.AddHours(-1), intervalDays: 7);
        AddCard(networks);

        var result = await _service.GetDecksAsync(Warsaw, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var decks = result.Value!;
        Assert.Equal([algebra.Id, networks.Id, _deck.Id], decks.Select(d => d.DeckId));

        Assert.Equal(new FlashcardDeckStudySummaryDto(algebra.Id, "Algebra", algebra.UploadedFileId, 0, 0, 0, null), decks[0]);
        Assert.Equal(1, decks[1].NewCount);
        Assert.Equal(
            new FlashcardDeckStudySummaryDto(_deck.Id, "Bazy danych", _deck.UploadedFileId, 5, 1, 2, EndOfLocalDay.AddHours(9)),
            decks[2]);
    }

    [Fact]
    public async Task GetDecks_WithoutDecks_ReturnsEmptyList()
    {
        _repository.Decks.Clear();

        var result = await _service.GetDecksAsync(Warsaw, CancellationToken.None);

        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task GetDecks_RequiresValidTimeZone()
    {
        var result = await _service.GetDecksAsync("Mars/Olympus", CancellationToken.None);

        Assert.Equal(FlashcardStudyErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task Review_NewCardKnown_CreatesStateAndHistory()
    {
        var card = AddCard();

        var result = await ReviewAsync(card, known: true);

        Assert.Equal(new FlashcardReviewResultDto(card.Id, true, 1, 1, 2.5, Now.AddDays(1)), result.Value);
        var state = Assert.Single(_repository.States);
        Assert.Equal(Now.AddDays(1), state.DueAt);
        var review = Assert.Single(_repository.Reviews);
        Assert.True(review.Known);
        Assert.Equal(Now, review.ReviewedAt);
        Assert.Equal(1, review.IntervalDays);
    }

    [Fact]
    public async Task Review_Unknown_CardComesBackAtTheEndOfTodaysSession()
    {
        var forgotten = AddCard(question: "nie wiem", createdDaysAgo: 3);
        var fresh = AddCard(question: "nowa", createdDaysAgo: 2);
        var due = AddState(AddCard(question: "do powtórki"), dueAt: Now.AddHours(-1), reviewedAt: Now.AddDays(-1).AddHours(-1)).FlashcardId;

        await ReviewAsync(forgotten, known: false);
        var study = await StudyAsync();

        // Najpierw zaplanowane powtórki i nowe fiszki, a ta z „nie wiem” na koniec – nie od razu po zobaczeniu odpowiedzi.
        Assert.Equal([due, fresh.Id, forgotten.Id], study.Cards.Select(c => c.Id));
        Assert.False(study.Cards[2].IsNew);
        Assert.Equal(Now, study.Cards[2].DueAt);
        Assert.Equal(2, study.DueCount);
        Assert.Equal(1, study.NewCount);
        Assert.Equal(1, study.ReviewedTodayCount);
    }

    [Fact]
    public async Task Review_ExistingState_ReschedulesAndKeepsHistory()
    {
        var card = AddCard();
        var state = AddState(card, dueAt: Now.AddHours(-1), reviewedAt: Now.AddDays(-1).AddHours(-1));

        var result = await ReviewAsync(card, known: true);

        Assert.Equal(2, result.Value!.Repetitions);
        Assert.Equal(6, result.Value.IntervalDays);
        Assert.Equal(Now.AddDays(6), state.DueAt);
        Assert.Equal(2, state.Version);
        Assert.Single(_repository.States);
        Assert.Single(_repository.Reviews);
    }

    [Fact]
    public async Task Review_CardOfAnotherUser_IsNotFoundAndSavesNothing()
    {
        var foreign = AddCard(AddDeck(OtherUserId));

        var result = await ReviewAsync(foreign, known: true);

        Assert.Equal(FlashcardStudyErrorType.NotFound, result.Error!.Type);
        Assert.Empty(_repository.States);
        Assert.Empty(_repository.Reviews);
    }

    [Fact]
    public async Task Review_WithoutAnswer_IsRejected()
    {
        var result = await ReviewAsync(AddCard(), known: null);

        Assert.Equal(FlashcardStudyErrorType.Validation, result.Error!.Type);
        Assert.Empty(_repository.Reviews);
    }

    [Fact]
    public async Task Review_FirstAnswerFromTwoTabs_BuildsOnTheOtherTabsAnswer()
    {
        var card = AddCard();

        // Druga karta zapisała pierwszą odpowiedź „wiem” między naszym odczytem a zapisem.
        _repository.ConflictsLeft = 1;
        _repository.OnConflict = () => _repository.States.Add(FlashcardReviewState.Create(card.Id, 1, 1, 2.5, Now.AddDays(1), Now));

        var result = await ReviewAsync(card, known: true);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Repetitions);
        Assert.Equal(6, result.Value.IntervalDays);
        Assert.Single(_repository.States);
    }

    [Fact]
    public async Task Review_ConflictingTwice_ReturnsConflictWithoutSaving()
    {
        var card = AddCard();
        _repository.ConflictsLeft = 2;

        var result = await ReviewAsync(card, known: true);

        Assert.Equal(FlashcardStudyErrorType.Conflict, result.Error!.Type);
        Assert.Empty(_repository.Reviews);
    }

    private sealed class TestUser(Guid userId) : ICurrentUser
    {
        public Guid UserId => userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>Talie z tej samej listy co <see cref="FakeStudyRepository"/> – tylko odczyt potrzebny w trybie nauki.</summary>
    private sealed class FakeDeckRepository(List<FlashcardDeck> decks) : IFlashcardDeckRepository
    {
        public Task<IReadOnlyList<FlashcardDeck>> GetByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FlashcardDeck>>(decks.Where(d => d.OwnerId == ownerId).ToList());

        public Task<FlashcardDeck?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult(decks.FirstOrDefault(d => d.Id == id && d.OwnerId == ownerId));

        public Task AddAsync(FlashcardDeck deck, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DeleteAsync(FlashcardDeck deck, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>Dane w pamięci. Stany są zmieniane w miejscu (jak śledzone przez EF).</summary>
    private sealed class FakeStudyRepository : IFlashcardStudyRepository
    {
        public List<FlashcardDeck> Decks { get; } = [];

        public List<Flashcard> Cards { get; } = [];

        public List<FlashcardReviewState> States { get; } = [];

        public List<FlashcardReview> Reviews { get; } = [];

        /// <summary>Ile kolejnych zapisów zgłosi konflikt (jak druga karta zapisująca w tym samym momencie).</summary>
        public int ConflictsLeft { get; set; }

        /// <summary>Co „zrobiła” druga karta – wywoływane przy zgłoszeniu konfliktu.</summary>
        public Action? OnConflict { get; set; }

        public Task<IReadOnlyList<DeckCardDueDate>> GetDueDatesAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DeckCardDueDate>>(
                Cards.Where(c => Decks.Any(d => d.Id == c.DeckId && d.OwnerId == ownerId))
                    .Select(c => new DeckCardDueDate(c.DeckId, StateOf(c.Id)?.DueAt))
                    .ToList());

        public Task<IReadOnlyList<StudyCard>> GetCardsAsync(Guid deckId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StudyCard>>(
                Cards.Where(c => c.DeckId == deckId).Select(c => new StudyCard(c, StateOf(c.Id))).ToList());

        public Task<int> CountReviewsSinceAsync(Guid deckId, DateTime sinceUtc, CancellationToken cancellationToken) =>
            Task.FromResult(Reviews.Count(r => r.ReviewedAt >= sinceUtc && Cards.Any(c => c.Id == r.FlashcardId && c.DeckId == deckId)));

        public Task<StudyCard?> GetCardForReviewAsync(Guid flashcardId, Guid ownerId, CancellationToken cancellationToken)
        {
            var card = Cards.FirstOrDefault(c => c.Id == flashcardId && Decks.Any(d => d.Id == c.DeckId && d.OwnerId == ownerId));
            return Task.FromResult(card is null ? null : new StudyCard(card, StateOf(card.Id)));
        }

        public Task SaveReviewAsync(FlashcardReviewState state, bool isNewState, FlashcardReview review, CancellationToken cancellationToken)
        {
            if (ConflictsLeft > 0)
            {
                ConflictsLeft--;
                OnConflict?.Invoke();
                throw new FlashcardReviewConflictException();
            }

            if (isNewState)
            {
                // Jak klucz główny flashcard_id w bazie.
                if (StateOf(state.FlashcardId) is not null)
                {
                    throw new FlashcardReviewConflictException();
                }

                States.Add(state);
            }

            Reviews.Add(review);
            return Task.CompletedTask;
        }

        private FlashcardReviewState? StateOf(Guid flashcardId) => States.FirstOrDefault(s => s.FlashcardId == flashcardId);
    }
}
