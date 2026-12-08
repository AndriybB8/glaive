namespace StudyPlanner.Application.Flashcards;

/// <summary>
/// Talia na ekranie wyboru nauki – liczniki jak w <see cref="FlashcardStudyDto"/>, bez treści fiszek.
/// <paramref name="UploadedFileId"/> – plik, z którego powstała talia.
/// </summary>
public sealed record FlashcardDeckStudySummaryDto(
    Guid DeckId,
    string Name,
    Guid UploadedFileId,
    int TotalCount,
    int NewCount,
    int DueCount,
    DateTime? NextDueAt);

/// <summary>
/// Sesja nauki talii na dziś. <paramref name="Cards"/> – kolejka: najpierw fiszki do powtórki (od najdawniej zaległych),
/// potem nowe (w kolejności dodania). Fiszki z odpowiedzią „nie wiem” wracają do kolejki od razu.
/// </summary>
/// <param name="TotalCount">Wszystkie fiszki talii.</param>
/// <param name="NewCount">Jeszcze bez żadnej odpowiedzi.</param>
/// <param name="DueCount">Do powtórki dziś (termin przed końcem dzisiejszego dnia w strefie użytkownika).</param>
/// <param name="ReviewedTodayCount">Odpowiedzi udzielone dziś w tej talii.</param>
/// <param name="NextDueAt">Najbliższy termin spośród fiszek, których dziś nie trzeba powtarzać; null – takich nie ma.</param>
public sealed record FlashcardStudyDto(
    Guid DeckId,
    string DeckName,
    int TotalCount,
    int NewCount,
    int DueCount,
    int ReviewedTodayCount,
    DateTime? NextDueAt,
    IReadOnlyList<StudyCardDto> Cards);

/// <param name="IsNew">Jeszcze bez odpowiedzi – wtedy <paramref name="DueAt"/> = null.</param>
public sealed record StudyCardDto(Guid Id, string Question, string Answer, bool IsNew, DateTime? DueAt);

/// <summary>Odpowiedź w trybie nauki. Pole opcjonalne, żeby brak oceny dało się zgłosić czytelnym komunikatem.</summary>
/// <param name="Known">True – „wiem”, false – „nie wiem”.</param>
public sealed record RecordFlashcardReviewRequest(bool? Known);

/// <summary>Stan fiszki po odpowiedzi: kiedy ją powtórzyć (<paramref name="DueAt"/>, w UTC) i co ile dni.</summary>
/// <param name="IntervalDays">0 – fiszka wraca jeszcze w tej sesji.</param>
public sealed record FlashcardReviewResultDto(
    Guid FlashcardId,
    bool Known,
    int Repetitions,
    int IntervalDays,
    double EaseFactor,
    DateTime DueAt);
