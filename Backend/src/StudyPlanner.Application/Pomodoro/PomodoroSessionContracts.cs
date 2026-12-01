using StudyPlanner.Domain.Pomodoro;

namespace StudyPlanner.Application.Pomodoro;

/// <summary>
/// Ukończona sesja pracy wysłana przez timer. <paramref name="EndedAt"/> w UTC (np. "2026-12-01T10:25:00Z"),
/// <paramref name="DurationSeconds"/> – czas pracy bez pauz. Pola są opcjonalne, żeby brak wartości dało się
/// zgłosić czytelnym komunikatem walidacji.
/// </summary>
public sealed record RecordPomodoroSessionRequest(DateTime? EndedAt, int? DurationSeconds);

public sealed record PomodoroSessionDto(Guid Id, DateTime EndedAt, int DurationSeconds, DateTime CreatedAt)
{
    public static PomodoroSessionDto From(PomodoroSession session) =>
        new(session.Id, session.EndedAt, session.DurationSeconds, session.CreatedAt);
}

/// <param name="Created">False, gdy ta sesja była już zapisana (np. przez drugą kartę) – zwracamy wtedy zapisaną.</param>
public sealed record RecordedPomodoroSession(PomodoroSessionDto Session, bool Created);
