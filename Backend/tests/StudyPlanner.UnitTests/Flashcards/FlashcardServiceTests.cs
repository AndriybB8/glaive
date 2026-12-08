using StudyPlanner.Application.Common;
using StudyPlanner.Application.Files;
using StudyPlanner.Application.Flashcards;
using StudyPlanner.Application.TextExtraction;
using StudyPlanner.Domain.Files;
using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.UnitTests.Flashcards;

public class FlashcardServiceTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2027, 1, 10, 8, 0, 0, DateTimeKind.Utc);
    private const string ContentHash = "0000000000000000000000000000000000000000000000000000000000000000";

    private readonly FakeFlashcardDeckRepository _decks = new();
    private readonly FakeFlashcardRepository _cards = new();
    private readonly FakeAttemptRepository _attempts = new();
    private readonly FakeUploadedFileRepository _files = new();
    private readonly FakeFileStorage _storage = new();
    private readonly FakeFlashcardGenerator _generator = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(Now));
    private readonly TestUser _currentUser = new(OwnerId);
    private readonly FlashcardService _service;

    private readonly UploadedFile _file;

    public FlashcardServiceTests()
    {
        var extractors = new TextExtractorResolver([new FakeTextExtractor("text/plain", "Wyciągnięty tekst.")]);
        _service = new FlashcardService(_decks, _cards, _attempts, _files, _storage, extractors, _generator, _currentUser, _time);

        _file = UploadedFile.Create(OwnerId, "wyklad.txt", "owner/file.txt", "text/plain", 100, ContentHash.Substring(0, 64), Now);
        _files.Files.Add(_file);
        _storage.Content["owner/file.txt"] = [1, 2, 3];
    }

    private Task<FlashcardResult<FlashcardDeckWithCardsDto>> GenerateAsync() =>
        _service.GenerateAsync(_file.Id, CancellationToken.None);

    [Fact]
    public async Task Generate_CreatesDeckAndCardsFromExtractedText()
    {
        _generator.Result = [new("Pytanie 1?", "Odpowiedź 1."), new("Pytanie 2?", "Odpowiedź 2.")];

        var result = await GenerateAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal("wyklad.txt", result.Value!.Deck.Name);
        Assert.Equal(2, result.Value.Flashcards.Count);
        Assert.Equal("Pytanie 1?", result.Value.Flashcards[0].Question);
        Assert.Single(_decks.Decks);
        Assert.Equal(2, _cards.Cards.Count);
    }

    [Fact]
    public async Task Generate_PassesExtractedTextToGenerator()
    {
        await GenerateAsync();

        Assert.Equal("Wyciągnięty tekst.", _generator.LastSourceText);
    }

    [Fact]
    public async Task Generate_RecordsAttempt()
    {
        await GenerateAsync();

        Assert.Equal(1, await _attempts.CountTodayAsync(OwnerId, DateOnly.FromDateTime(Now), CancellationToken.None));
    }

    [Fact]
    public async Task Generate_WhenDailyLimitReached_FailsWithoutCallingGenerator()
    {
        for (var i = 0; i < 3; i++)
        {
            _attempts.Attempts.Add(FlashcardGenerationAttempt.Create(OwnerId, Now));
        }

        var result = await GenerateAsync();

        Assert.Equal(FlashcardErrorType.DailyLimitReached, result.Error!.Type);
        Assert.Equal(0, _generator.CallCount);
        Assert.Empty(_decks.Decks);
    }

    [Fact]
    public async Task Generate_FileNotFound_DoesNotCountAttempt()
    {
        var result = await _service.GenerateAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(FlashcardErrorType.NotFound, result.Error!.Type);
        Assert.Empty(_attempts.Attempts);
    }

    [Fact]
    public async Task Generate_FileOfAnotherUser_IsNotFound()
    {
        _currentUser.UserId = OtherUserId;

        var result = await GenerateAsync();

        Assert.Equal(FlashcardErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Generate_WhenGeneratorThrows_ReturnsGenerationFailed_ButAttemptStillCounted()
    {
        _generator.ThrowOnCall = new HttpRequestException("Gemini niedostępne");

        var result = await GenerateAsync();

        Assert.Equal(FlashcardErrorType.GenerationFailed, result.Error!.Type);
        Assert.Single(_attempts.Attempts);
        Assert.Empty(_decks.Decks);
    }

    [Fact]
    public async Task GetAll_ReturnsOnlyOwnDecksNewestFirst()
    {
        await GenerateAsync();
        _time.Advance(TimeSpan.FromMinutes(1));
        var secondFile = UploadedFile.Create(OwnerId, "wyklad2.txt", "owner/file2.txt", "text/plain", 100, ContentHash, Now.AddMinutes(1));
        _files.Files.Add(secondFile);
        _storage.Content["owner/file2.txt"] = [1];
        await _service.GenerateAsync(secondFile.Id, CancellationToken.None);

        var result = await _service.GetAllAsync(CancellationToken.None);

        Assert.Equal(["wyklad2.txt", "wyklad.txt"], result.Select(d => d.Name));
    }

    [Fact]
    public async Task GetById_OfAnotherUser_IsNotFound()
    {
        var created = (await GenerateAsync()).Value!;
        _currentUser.UserId = OtherUserId;

        var result = await _service.GetByIdAsync(created.Deck.Id, CancellationToken.None);

        Assert.Equal(FlashcardErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task UpdateCard_ChangesQuestionAndAnswer_IncrementsVersion()
    {
        var created = (await GenerateAsync()).Value!;
        var card = created.Flashcards.Single();

        var result = await _service.UpdateCardAsync(
            created.Deck.Id, card.Id, new UpdateFlashcardRequest("Nowe pytanie?", "Nowa odpowiedź.", card.Version), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Nowe pytanie?", result.Value!.Question);
        Assert.Equal(2, result.Value.Version);
    }

    [Fact]
    public async Task UpdateCard_StaleVersion_ReturnsConflict()
    {
        var created = (await GenerateAsync()).Value!;
        var card = created.Flashcards.Single();
        await _service.UpdateCardAsync(created.Deck.Id, card.Id, new UpdateFlashcardRequest("A", "B", card.Version), CancellationToken.None);

        var result = await _service.UpdateCardAsync(created.Deck.Id, card.Id, new UpdateFlashcardRequest("C", "D", card.Version), CancellationToken.None);

        Assert.Equal(FlashcardErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task UpdateCard_EmptyQuestion_ReturnsValidation()
    {
        var created = (await GenerateAsync()).Value!;
        var card = created.Flashcards.Single();

        var result = await _service.UpdateCardAsync(
            created.Deck.Id, card.Id, new UpdateFlashcardRequest("", "Odpowiedź", card.Version), CancellationToken.None);

        Assert.Equal(FlashcardErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task UpdateCard_OfAnotherUsersDeck_IsNotFound()
    {
        var created = (await GenerateAsync()).Value!;
        var card = created.Flashcards.Single();
        _currentUser.UserId = OtherUserId;

        var result = await _service.UpdateCardAsync(
            created.Deck.Id, card.Id, new UpdateFlashcardRequest("A", "B", card.Version), CancellationToken.None);

        Assert.Equal(FlashcardErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task DeleteCard_RemovesCard()
    {
        var created = (await GenerateAsync()).Value!;
        var card = created.Flashcards.Single();

        var result = await _service.DeleteCardAsync(created.Deck.Id, card.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(_cards.Cards);
    }

    [Fact]
    public async Task DeleteCard_DoesNotRestoreDailyLimit()
    {
        var created = (await GenerateAsync()).Value!;
        await _service.DeleteCardAsync(created.Deck.Id, created.Flashcards.Single().Id, CancellationToken.None);

        var countAfterDelete = await _attempts.CountTodayAsync(OwnerId, DateOnly.FromDateTime(Now), CancellationToken.None);

        Assert.Equal(1, countAfterDelete);
    }

    [Fact]
    public async Task DeleteDeck_RemovesDeckAndItIsNoLongerListed()
    {
        var created = (await GenerateAsync()).Value!;

        var result = await _service.DeleteDeckAsync(created.Deck.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(await _service.GetAllAsync(CancellationToken.None));
    }

    [Fact]
    public async Task DeleteDeck_OfAnotherUser_IsNotFound()
    {
        var created = (await GenerateAsync()).Value!;
        _currentUser.UserId = OtherUserId;

        var result = await _service.DeleteDeckAsync(created.Deck.Id, CancellationToken.None);

        Assert.Equal(FlashcardErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Generate_WhenExtractionFails_DoesNotCountAttempt()
    {
        var extractors = new TextExtractorResolver([new ThrowingTextExtractor("text/plain")]);
        var service = new FlashcardService(_decks, _cards, _attempts, _files, _storage, extractors, _generator, _currentUser, _time);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GenerateAsync(_file.Id, CancellationToken.None));

        Assert.Empty(_attempts.Attempts);
    }

    private sealed class ThrowingTextExtractor(string contentType) : ITextExtractor
    {
        public bool CanHandle(string ct) => ct == contentType;

        public Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Uszkodzony plik.");
    }

    private sealed class TestUser(Guid userId) : ICurrentUser
    {
        public Guid UserId { get; set; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now = _now.Add(by);
    }

    private sealed class FakeTextExtractor(string contentType, string result) : ITextExtractor
    {
        public bool CanHandle(string ct) => ct == contentType;

        public Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken) => Task.FromResult(result);
    }

    private sealed class FakeFlashcardGenerator : IFlashcardGenerator
    {
        public List<GeneratedFlashcard> Result { get; set; } = [new("Pytanie?", "Odpowiedź.")];
        public int CallCount { get; private set; }
        public string? LastSourceText { get; private set; }
        public Exception? ThrowOnCall { get; set; }

        public Task<IReadOnlyList<GeneratedFlashcard>> GenerateAsync(string sourceText, CancellationToken cancellationToken)
        {
            CallCount++;
            LastSourceText = sourceText;

            if (ThrowOnCall is { } ex)
            {
                throw ex;
            }

            return Task.FromResult<IReadOnlyList<GeneratedFlashcard>>(Result);
        }
    }

    private sealed class FakeFlashcardDeckRepository : IFlashcardDeckRepository
    {
        public List<FlashcardDeck> Decks { get; } = [];
        public Task<IReadOnlyList<FlashcardDeck>> GetByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FlashcardDeck>>(Decks.Where(d => d.OwnerId == ownerId).ToList());

        public Task<FlashcardDeck?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult(Decks.FirstOrDefault(d => d.Id == id && d.OwnerId == ownerId));

        public Task AddAsync(FlashcardDeck deck, CancellationToken cancellationToken)
        {
            Decks.Add(deck);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(FlashcardDeck deck, CancellationToken cancellationToken)
        {
            Decks.Remove(deck);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeFlashcardRepository : IFlashcardRepository
    {
        public List<Flashcard> Cards { get; } = [];
        public Task<IReadOnlyList<Flashcard>> GetByDeckAsync(Guid deckId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Flashcard>>(Cards.Where(c => c.DeckId == deckId).ToList());

        public Task<Flashcard?> GetByIdAsync(Guid id, Guid deckId, CancellationToken cancellationToken) =>
            Task.FromResult(Cards.FirstOrDefault(c => c.Id == id && c.DeckId == deckId));

        public Task AddRangeAsync(IReadOnlyList<Flashcard> flashcards, CancellationToken cancellationToken)
        {
            Cards.AddRange(flashcards);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Flashcard flashcard, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task DeleteAsync(Flashcard flashcard, CancellationToken cancellationToken)
        {
            Cards.Remove(flashcard);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAttemptRepository : IFlashcardGenerationAttemptRepository
    {
        public List<FlashcardGenerationAttempt> Attempts { get; } = [];

        public Task<int> CountTodayAsync(Guid userId, DateOnly today, CancellationToken cancellationToken)
        {
            var start = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var end = start.AddDays(1);

            return Task.FromResult(Attempts.Count(a => a.UserId == userId && a.CreatedAt >= start && a.CreatedAt < end));
        }

        public Task AddAsync(FlashcardGenerationAttempt attempt, CancellationToken cancellationToken)
        {
            Attempts.Add(attempt);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUploadedFileRepository : IUploadedFileRepository
    {
        public List<UploadedFile> Files { get; } = [];
        public Task<IReadOnlyList<UploadedFile>> GetByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<UploadedFile?> GetByIdAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult(Files.FirstOrDefault(f => f.Id == id && f.OwnerId == ownerId));
        public Task<UploadedFile?> GetByOwnerAndHashAsync(Guid ownerId, string contentHash, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task AddAsync(UploadedFile file, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UploadedFile file, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(UploadedFile file, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FakeFileStorage : IFileStorage
    {
        public Dictionary<string, byte[]> Content { get; } = [];
        public Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken) =>
            Task.FromResult<Stream>(new MemoryStream(Content[relativePath]));
        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
