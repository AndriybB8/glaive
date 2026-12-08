namespace StudyPlanner.Domain.Flashcards;

/// <summary>
/// Stan powtórek fiszki w algorytmie powtórek rozłożonych w czasie (SM-2): termin następnej powtórki
/// i to, jak dobrze fiszka jest zapamiętana. Jeden wiersz na fiszkę (kluczem jest <see cref="FlashcardId"/>).
/// Fiszka, której jeszcze nie powtarzano, nie ma stanu – jest nowa. Wszystkie daty są w UTC.
/// </summary>
public class FlashcardReviewState
{
    /// <summary>Łatwość nowej fiszki w SM-2.</summary>
    public const double DefaultEaseFactor = 2.5;

    /// <summary>Najniższa łatwość w SM-2 – niżej odstępy rosłyby zbyt wolno.</summary>
    public const double MinEaseFactor = 1.3;

    /// <summary>Najdłuższy odstęp między powtórkami (10 lat) – zabezpieczenie przed przepełnieniem dat.</summary>
    public const int MaxIntervalDays = 3650;

    /// <summary>Fiszka i zarazem klucz główny. W bazie: klucz obcy do tabeli flashcards.</summary>
    public Guid FlashcardId { get; private set; }

    /// <summary>Ile razy z rzędu odpowiedziano „wiem” – „nie wiem” zeruje licznik.</summary>
    public int Repetitions { get; private set; }

    /// <summary>Odstęp do następnej powtórki w dniach; 0 – jeszcze raz w tej samej sesji.</summary>
    public int IntervalDays { get; private set; }

    /// <summary>Łatwość fiszki (E-Factor) – mnożnik kolejnych odstępów.</summary>
    public double EaseFactor { get; private set; }

    /// <summary>Termin następnej powtórki.</summary>
    public DateTime DueAt { get; private set; }

    public DateTime LastReviewedAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    /// <summary>Zwiększana przy każdej zmianie (concurrency token w EF Core) – odpowiedź z dwóch kart naraz.</summary>
    public int Version { get; private set; }

    // Wymagany przez EF Core.
    private FlashcardReviewState()
    {
    }

    /// <summary>Stan po pierwszej odpowiedzi na fiszkę.</summary>
    public static FlashcardReviewState Create(
        Guid flashcardId,
        int repetitions,
        int intervalDays,
        double easeFactor,
        DateTime dueAt,
        DateTime utcNow)
    {
        EnsureUtc(utcNow, nameof(utcNow));
        EnsureValid(repetitions, intervalDays, easeFactor, dueAt, utcNow);

        return new FlashcardReviewState
        {
            FlashcardId = flashcardId,
            Repetitions = repetitions,
            IntervalDays = intervalDays,
            EaseFactor = easeFactor,
            DueAt = dueAt,
            LastReviewedAt = utcNow,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
            Version = 1,
        };
    }

    /// <summary>Nowy termin i parametry po kolejnej odpowiedzi.</summary>
    public void Reschedule(int repetitions, int intervalDays, double easeFactor, DateTime dueAt, DateTime utcNow)
    {
        EnsureUtc(utcNow, nameof(utcNow));
        EnsureValid(repetitions, intervalDays, easeFactor, dueAt, utcNow);

        Repetitions = repetitions;
        IntervalDays = intervalDays;
        EaseFactor = easeFactor;
        DueAt = dueAt;
        LastReviewedAt = utcNow;
        UpdatedAt = utcNow;
        Version++;
    }

    private static void EnsureUtc(DateTime value, string paramName)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Data musi być w UTC.", paramName);
        }
    }

    private static void EnsureValid(int repetitions, int intervalDays, double easeFactor, DateTime dueAt, DateTime utcNow)
    {
        if (repetitions < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(repetitions), "Liczba powtórek nie może być ujemna.");
        }

        if (intervalDays < 0 || intervalDays > MaxIntervalDays)
        {
            throw new ArgumentOutOfRangeException(nameof(intervalDays), $"Odstęp musi wynosić od 0 do {MaxIntervalDays} dni.");
        }

        if (!double.IsFinite(easeFactor) || easeFactor < MinEaseFactor)
        {
            throw new ArgumentOutOfRangeException(nameof(easeFactor), $"Łatwość fiszki nie może być mniejsza niż {MinEaseFactor}.");
        }

        EnsureUtc(dueAt, nameof(dueAt));

        if (dueAt < utcNow)
        {
            throw new ArgumentException("Termin następnej powtórki nie może być wcześniejszy niż odpowiedź.", nameof(dueAt));
        }
    }
}
