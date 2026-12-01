using StudyPlanner.Domain.Calendar;

namespace StudyPlanner.Application.Statistics;

/// <summary>Liczba zadań ukończonych jednego dnia (w strefie użytkownika).</summary>
public sealed record DailyTaskCompletions(DateOnly Date, int Count);

/// <summary>Sesje Pomodoro zakończone jednego dnia (w strefie użytkownika) i ich łączny czas.</summary>
public sealed record DailyFocus(DateOnly Date, int Sessions, int Seconds);

/// <summary>
/// Zapytania statystyk. Liczą i grupują po dniach w bazie: chwile z <paramref name="window"/>
/// (od <see cref="CalendarWindow.FromUtc"/> włącznie do <see cref="CalendarWindow.ToUtc"/> wyłącznie), dzień – w strefie IANA.
/// Zwracają tylko dni z aktywnością.
/// </summary>
public interface IStatisticsRepository
{
    /// <summary>
    /// Zadania ukończone w oknie, w harmonogramach użytkownika i wspólnych po przyjęciu zaproszenia
    /// (ten sam dostęp co przy podglądzie harmonogramów).
    /// </summary>
    Task<IReadOnlyList<DailyTaskCompletions>> GetCompletedTasksPerDayAsync(
        Guid userId,
        CalendarWindow window,
        string timeZone,
        CancellationToken cancellationToken);

    /// <summary>Sesje Pomodoro użytkownika zakończone w oknie; dzień sesji to dzień jej końca.</summary>
    Task<IReadOnlyList<DailyFocus>> GetFocusPerDayAsync(
        Guid userId,
        CalendarWindow window,
        string timeZone,
        CancellationToken cancellationToken);
}
