using StudyPlanner.Application.Common;
using StudyPlanner.Domain.Pomodoro;

namespace StudyPlanner.Application.Pomodoro;

/// <summary>
/// Zapis ukończonych sesji pracy z timera Pomodoro – źródło „czasu nauki” w statystykach.
/// Zapis jest idempotentny: ta sama sesja (ta sama chwila końca) wysłana z kilku kart zapisuje się raz.
/// </summary>
public sealed class PomodoroSessionService(
    IPomodoroSessionRepository repository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Krótsze sesje (np. pominięta faza po kilku sekundach) nie liczą się jako nauka.</summary>
    public const int MinRecordedSeconds = 60;

    /// <summary>Zapas na różnicę zegarów przeglądarki i serwera.</summary>
    public static readonly TimeSpan MaxClockSkew = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Starszych sesji nie przyjmujemy: timer zostawiony na długo „nadrabia” fazy, których nikt nie przepracował,
    /// a przeglądarka i tak wysyła tylko świeżo zakończone sesje.
    /// </summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(24);

    public async Task<PomodoroSessionResult<RecordedPomodoroSession>> RecordAsync(
        RecordPomodoroSessionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.EndedAt is not { } endedAt)
        {
            return Invalid("Podaj koniec sesji (endedAt).");
        }

        // Czas bez strefy (bez „Z” albo przesunięcia) byłby niejednoznaczny.
        if (endedAt.Kind == DateTimeKind.Unspecified)
        {
            return Invalid("Podaj koniec sesji w UTC, np. 2026-12-01T10:25:00Z.");
        }

        endedAt = endedAt.ToUniversalTime();

        if (request.DurationSeconds is not { } durationSeconds)
        {
            return Invalid("Podaj czas sesji w sekundach (durationSeconds).");
        }

        if (durationSeconds < MinRecordedSeconds || durationSeconds > PomodoroSession.MaxDurationSeconds)
        {
            return Invalid($"Czas sesji musi mieścić się w zakresie {MinRecordedSeconds}–{PomodoroSession.MaxDurationSeconds} s.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (endedAt > now + MaxClockSkew)
        {
            return Invalid("Sesja nie może kończyć się w przyszłości.");
        }

        if (endedAt < now - MaxAge)
        {
            return Invalid("Można zapisać tylko sesję zakończoną w ciągu ostatnich 24 godzin.");
        }

        var session = PomodoroSession.Create(currentUser.UserId, endedAt, durationSeconds, now);

        if (await repository.AddAsync(session, cancellationToken))
        {
            return PomodoroSessionResult<RecordedPomodoroSession>.Success(new(PomodoroSessionDto.From(session), Created: true));
        }

        // Ta sesja jest już zapisana (np. przez drugą kartę) – zwracamy zapisaną, bez zmian.
        var existing = await repository.GetByEndAsync(currentUser.UserId, endedAt, cancellationToken);

        return PomodoroSessionResult<RecordedPomodoroSession>.Success(
            new(PomodoroSessionDto.From(existing ?? session), Created: false));
    }

    private static PomodoroSessionResult<RecordedPomodoroSession> Invalid(string message) =>
        PomodoroSessionResult<RecordedPomodoroSession>.Failure(new PomodoroSessionError(PomodoroSessionErrorType.Validation, message));
}
