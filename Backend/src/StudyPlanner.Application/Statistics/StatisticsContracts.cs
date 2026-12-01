namespace StudyPlanner.Application.Statistics;

/// <summary>
/// Podsumowanie postępów w nauce za okres <paramref name="From"/>–<paramref name="To"/> (dni włącznie, w strefie
/// <paramref name="TimeZone"/>): sumy za cały okres i <paramref name="Days"/> – każdy dzień okresu, także bez aktywności (zera).
/// </summary>
/// <param name="CompletedTasks">Zadania ukończone w okresie – w harmonogramach, do których użytkownik ma dostęp.</param>
/// <param name="FocusSeconds">Czas pracy w sesjach Pomodoro (bez pauz).</param>
/// <param name="PomodoroSessions">Liczba ukończonych sesji pracy Pomodoro.</param>
public sealed record StatisticsSummaryDto(
    DateOnly From,
    DateOnly To,
    string TimeZone,
    int CompletedTasks,
    int FocusSeconds,
    int PomodoroSessions,
    IReadOnlyList<StatisticsDayDto> Days);

public sealed record StatisticsDayDto(DateOnly Date, int CompletedTasks, int FocusSeconds, int PomodoroSessions);
