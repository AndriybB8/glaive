namespace StudyPlanner.Domain.Flashcards;

/// <summary>
/// Jedna odpowiedź na fiszkę w trybie nauki – historia odpowiedzi. Zapisuje ocenę („wiem” / „nie wiem”)
/// i to, jak po niej ustawiono fiszkę (odstęp i łatwość), żeby dało się odtworzyć przebieg nauki.
/// Wpisów się nie zmienia. Daty są w UTC.
/// </summary>
public class FlashcardReview
{
    public Guid Id { get; private set; }

    public Guid FlashcardId { get; private set; }

    /// <summary>True – „wiem”, false – „nie wiem”.</summary>
    public bool Known { get; private set; }

    public DateTime ReviewedAt { get; private set; }

    /// <summary>Odstęp do następnej powtórki ustalony po tej odpowiedzi.</summary>
    public int IntervalDays { get; private set; }

    /// <summary>Łatwość fiszki po tej odpowiedzi.</summary>
    public double EaseFactor { get; private set; }

    // Wymagany przez EF Core.
    private FlashcardReview()
    {
    }

    public static FlashcardReview Create(Guid flashcardId, bool known, int intervalDays, double easeFactor, DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Data musi być w UTC.", nameof(utcNow));
        }

        if (intervalDays < 0 || intervalDays > FlashcardReviewState.MaxIntervalDays)
        {
            throw new ArgumentOutOfRangeException(
                nameof(intervalDays), $"Odstęp musi wynosić od 0 do {FlashcardReviewState.MaxIntervalDays} dni.");
        }

        if (!double.IsFinite(easeFactor) || easeFactor < FlashcardReviewState.MinEaseFactor)
        {
            throw new ArgumentOutOfRangeException(
                nameof(easeFactor), $"Łatwość fiszki nie może być mniejsza niż {FlashcardReviewState.MinEaseFactor}.");
        }

        return new FlashcardReview
        {
            Id = Guid.NewGuid(),
            FlashcardId = flashcardId,
            Known = known,
            ReviewedAt = utcNow,
            IntervalDays = intervalDays,
            EaseFactor = easeFactor,
        };
    }
}
