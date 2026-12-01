using StudyPlanner.Application.Common;
using StudyPlanner.Domain.Calendar;

namespace StudyPlanner.Application.Statistics;

/// <summary>
/// Podsumowanie postępów w nauce: ukończone zadania i czas pracy w Pomodoro, dzień po dniu w strefie użytkownika.
/// Wyniki fiszek dojdą, gdy powstaną fiszki (SCRUM-121/122).
/// </summary>
public sealed class StatisticsService(IStatisticsRepository repository, ICurrentUser currentUser)
{
    /// <summary>Najdłuższy okres jednego zapytania – rok (z dniem przestępnym).</summary>
    public const int MaxRangeDays = 366;

    /// <param name="from">Pierwszy dzień okresu.</param>
    /// <param name="to">Ostatni dzień okresu (włącznie).</param>
    /// <param name="timeZone">Strefa IANA użytkownika – wyznacza, do którego dnia należy ukończenie albo sesja.</param>
    public async Task<StatisticsResult<StatisticsSummaryDto>> GetSummaryAsync(
        DateOnly? from,
        DateOnly? to,
        string? timeZone,
        CancellationToken cancellationToken)
    {
        if (from is null || to is null)
        {
            return Invalid("Podaj okres: from i to (yyyy-MM-dd).");
        }

        if (to < from)
        {
            return Invalid("Koniec okresu nie może być wcześniejszy niż jego początek.");
        }

        if (to.Value.DayNumber - from.Value.DayNumber + 1 > MaxRangeDays)
        {
            return Invalid($"Okres może obejmować maksymalnie {MaxRangeDays} dni.");
        }

        var timeZoneId = timeZone?.Trim();
        if (string.IsNullOrEmpty(timeZoneId))
        {
            return Invalid("Podaj strefę czasową, np. Europe/Warsaw.");
        }

        if (!CalendarEvent.IsValidTimeZone(timeZoneId))
        {
            return Invalid("Nieznana strefa czasowa – podaj identyfikator IANA, np. Europe/Warsaw.");
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var window = CalendarWindow.For(from.Value, to.Value, zone);
        var userId = currentUser.UserId;

        var completions = await repository.GetCompletedTasksPerDayAsync(userId, window, zone.Id, cancellationToken);
        var focus = await repository.GetFocusPerDayAsync(userId, window, zone.Id, cancellationToken);

        var completedByDay = completions.ToDictionary(c => c.Date, c => c.Count);
        var focusByDay = focus.ToDictionary(f => f.Date);

        var days = new List<StatisticsDayDto>(to.Value.DayNumber - from.Value.DayNumber + 1);
        for (var date = from.Value; date <= to.Value; date = date.AddDays(1))
        {
            var dayFocus = focusByDay.GetValueOrDefault(date);
            days.Add(new StatisticsDayDto(
                date,
                completedByDay.GetValueOrDefault(date),
                dayFocus?.Seconds ?? 0,
                dayFocus?.Sessions ?? 0));
        }

        return StatisticsResult<StatisticsSummaryDto>.Success(new StatisticsSummaryDto(
            from.Value,
            to.Value,
            zone.Id,
            days.Sum(d => d.CompletedTasks),
            days.Sum(d => d.FocusSeconds),
            days.Sum(d => d.PomodoroSessions),
            days));
    }

    private static StatisticsResult<StatisticsSummaryDto> Invalid(string message) =>
        StatisticsResult<StatisticsSummaryDto>.Failure(new StatisticsError(StatisticsErrorType.Validation, message));
}
