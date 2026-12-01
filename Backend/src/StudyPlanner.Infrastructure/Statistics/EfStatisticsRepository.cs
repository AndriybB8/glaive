using Microsoft.EntityFrameworkCore;
using StudyPlanner.Application.Statistics;
using StudyPlanner.Domain.Calendar;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Statistics;

/// <summary>
/// Statystyki liczone w PostgreSQL. Dzień w strefie użytkownika: TimeZoneInfo.ConvertTimeBySystemTimeZoneId
/// Npgsql tłumaczy na „AT TIME ZONE”, a .Date na date_trunc('day', …) – grupowanie i sumy robi baza.
/// Zakres zawęża indeks: tasks (schedule_id, completed_at) i pomodoro_sessions (user_id, ended_at).
/// </summary>
public sealed class EfStatisticsRepository(AppDbContext db) : IStatisticsRepository
{
    public async Task<IReadOnlyList<DailyTaskCompletions>> GetCompletedTasksPerDayAsync(
        Guid userId,
        CalendarWindow window,
        string timeZone,
        CancellationToken cancellationToken)
    {
        var (fromUtc, toUtc) = (window.FromUtc, window.ToUtc);

        var rows = await db.Tasks
            .AsNoTracking()
            .Where(t => t.CompletedAt >= fromUtc && t.CompletedAt < toUtc)
            .Where(t => db.Schedules.Any(s => s.Id == t.ScheduleId && s.UserId == userId)
                || db.ScheduleMembers.Any(m => m.ScheduleId == t.ScheduleId && m.UserId == userId && m.AcceptedAt != null))
            .GroupBy(t => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(t.CompletedAt!.Value, timeZone).Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new DailyTaskCompletions(DateOnly.FromDateTime(r.Day), r.Count)).ToList();
    }

    public async Task<IReadOnlyList<DailyFocus>> GetFocusPerDayAsync(
        Guid userId,
        CalendarWindow window,
        string timeZone,
        CancellationToken cancellationToken)
    {
        var (fromUtc, toUtc) = (window.FromUtc, window.ToUtc);

        var rows = await db.PomodoroSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.EndedAt >= fromUtc && s.EndedAt < toUtc)
            .GroupBy(s => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(s.EndedAt, timeZone).Date)
            .Select(g => new { Day = g.Key, Sessions = g.Count(), Seconds = g.Sum(s => s.DurationSeconds) })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new DailyFocus(DateOnly.FromDateTime(r.Day), r.Sessions, r.Seconds)).ToList();
    }
}
