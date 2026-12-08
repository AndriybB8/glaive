namespace StudyPlanner.Domain.Flashcards;

/// <summary>Wynik algorytmu: nowe parametry fiszki i termin następnej powtórki.</summary>
public sealed record FlashcardSchedule(int Repetitions, int IntervalDays, double EaseFactor, DateTime DueAt);

/// <summary>
/// Powtórki rozłożone w czasie według SM-2 (SuperMemo 2) dla ocen „wiem” / „nie wiem”.
/// <list type="bullet">
/// <item>„wiem” = jakość 4: kolejne odstępy 1 dzień, 6 dni, potem poprzedni odstęp × łatwość; łatwość bez zmian.</item>
/// <item>„nie wiem” = jakość 2: od początku (licznik 0), łatwość −0,32 (najmniej 1,3), fiszka wraca jeszcze w tej sesji.</item>
/// </list>
/// Łatwość zmienia się jak w SM-2: EF' = EF + (0,1 − (5 − q)(0,08 + (5 − q)·0,02)).
/// </summary>
public static class FlashcardScheduler
{
    public const int KnownQuality = 4;
    public const int UnknownQuality = 2;
    public const int FirstIntervalDays = 1;
    public const int SecondIntervalDays = 6;

    /// <summary>
    /// Parametry po odpowiedzi. <paramref name="current"/> = null – fiszka nowa (jeszcze bez odpowiedzi).
    /// Termin to chwila odpowiedzi + odstęp (przy „nie wiem” – od razu).
    /// </summary>
    public static FlashcardSchedule Next(FlashcardReviewState? current, bool known, DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Data musi być w UTC.", nameof(utcNow));
        }

        var easeFactor = NextEaseFactor(current?.EaseFactor ?? FlashcardReviewState.DefaultEaseFactor, known ? KnownQuality : UnknownQuality);

        if (!known)
        {
            return new FlashcardSchedule(0, 0, easeFactor, utcNow);
        }

        var repetitions = (current?.Repetitions ?? 0) + 1;
        var intervalDays = repetitions switch
        {
            1 => FirstIntervalDays,
            2 => SecondIntervalDays,
            _ => GrowInterval(current!.IntervalDays, easeFactor),
        };

        return new FlashcardSchedule(repetitions, intervalDays, easeFactor, utcNow.AddDays(intervalDays));
    }

    private static double NextEaseFactor(double easeFactor, int quality)
    {
        var penalty = 5 - quality;
        var next = easeFactor + (0.1 - penalty * (0.08 + penalty * 0.02));

        // Zaokrąglenie do setnych – bez szumu liczb zmiennoprzecinkowych w bazie i w odpowiedziach API.
        return Math.Max(FlashcardReviewState.MinEaseFactor, Math.Round(next, 2, MidpointRounding.AwayFromZero));
    }

    private static int GrowInterval(int previousIntervalDays, double easeFactor)
    {
        var grown = Math.Round(previousIntervalDays * easeFactor, MidpointRounding.AwayFromZero);

        // Każda kolejna poprawna odpowiedź wydłuża odstęp – co najmniej o dzień.
        return (int)Math.Min(FlashcardReviewState.MaxIntervalDays, Math.Max(previousIntervalDays + 1, grown));
    }
}
