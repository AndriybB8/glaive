using System.Globalization;
using StudyPlanner.Application.Common;
using StudyPlanner.Application.Statistics;
using StudyPlanner.Domain.Calendar;

namespace StudyPlanner.UnitTests.Statistics;

public class StatisticsServiceTests
{
    private const string Warsaw = "Europe/Warsaw";

    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateOnly Nov23 = new(2026, 11, 23);
    private static readonly DateOnly Nov29 = new(2026, 11, 29);

    private readonly FakeStatisticsRepository _repository = new();
    private readonly StatisticsService _service;

    public StatisticsServiceTests()
    {
        _service = new StatisticsService(_repository, new TestUser(UserId));
    }

    private async Task<StatisticsSummaryDto> GetWeekAsync(string timeZone = Warsaw)
    {
        var result = await _service.GetSummaryAsync(Nov23, Nov29, timeZone, CancellationToken.None);
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value!;
    }

    [Fact]
    public async Task Summary_HasEveryDayOfPeriodWithZerosWhenNothingHappened()
    {
        var summary = await GetWeekAsync();

        Assert.Equal(Nov23, summary.From);
        Assert.Equal(Nov29, summary.To);
        Assert.Equal(Warsaw, summary.TimeZone);
        Assert.Equal(7, summary.Days.Count);
        Assert.Equal(Nov23, summary.Days[0].Date);
        Assert.Equal(Nov29, summary.Days[^1].Date);
        Assert.All(summary.Days, d => Assert.Equal((0, 0, 0), (d.CompletedTasks, d.FocusSeconds, d.PomodoroSessions)));
        Assert.Equal((0, 0, 0), (summary.CompletedTasks, summary.FocusSeconds, summary.PomodoroSessions));
    }

    [Fact]
    public async Task Summary_PutsDailyValuesOnTheirDaysAndSumsThem()
    {
        _repository.Completions.Add(new DailyTaskCompletions(Nov23, 2));
        _repository.Completions.Add(new DailyTaskCompletions(Nov23.AddDays(3), 1));
        _repository.Focus.Add(new DailyFocus(Nov23, 2, 3000));
        _repository.Focus.Add(new DailyFocus(Nov29, 1, 1500));

        var summary = await GetWeekAsync();

        var monday = summary.Days[0];
        Assert.Equal(2, monday.CompletedTasks);
        Assert.Equal(3000, monday.FocusSeconds);
        Assert.Equal(2, monday.PomodoroSessions);

        var thursday = summary.Days[3];
        Assert.Equal((1, 0, 0), (thursday.CompletedTasks, thursday.FocusSeconds, thursday.PomodoroSessions));

        var sunday = summary.Days[^1];
        Assert.Equal((0, 1500, 1), (sunday.CompletedTasks, sunday.FocusSeconds, sunday.PomodoroSessions));

        Assert.Equal(3, summary.CompletedTasks);
        Assert.Equal(4500, summary.FocusSeconds);
        Assert.Equal(3, summary.PomodoroSessions);
    }

    [Fact]
    public async Task Summary_IgnoresRowsOutsidePeriod()
    {
        _repository.Completions.Add(new DailyTaskCompletions(Nov23.AddDays(-1), 5));
        _repository.Focus.Add(new DailyFocus(Nov29.AddDays(1), 1, 1500));

        var summary = await GetWeekAsync();

        Assert.Equal((0, 0, 0), (summary.CompletedTasks, summary.FocusSeconds, summary.PomodoroSessions));
    }

    [Fact]
    public async Task Summary_AsksRepositoryForViewerDaysInUtcAndCanonicalZone()
    {
        await GetWeekAsync(" europe/warsaw ");

        var (userId, window, timeZone) = Assert.Single(_repository.CompletionQueries);
        Assert.Equal(UserId, userId);
        Assert.Equal(Warsaw, timeZone);

        // Północ 23.11 i 30.11 w Warszawie (UTC+1).
        Assert.Equal(new DateTime(2026, 11, 22, 23, 0, 0, DateTimeKind.Utc), window.FromUtc);
        Assert.Equal(new DateTime(2026, 11, 29, 23, 0, 0, DateTimeKind.Utc), window.ToUtc);
        Assert.Equal((UserId, window, Warsaw), Assert.Single(_repository.FocusQueries));
    }

    [Fact]
    public async Task Summary_AllowsOneDayAndMaxRange()
    {
        var oneDay = await _service.GetSummaryAsync(Nov23, Nov23, Warsaw, CancellationToken.None);
        var year = await _service.GetSummaryAsync(Nov23, Nov23.AddDays(StatisticsService.MaxRangeDays - 1), Warsaw, CancellationToken.None);

        Assert.Single(oneDay.Value!.Days);
        Assert.Equal(StatisticsService.MaxRangeDays, year.Value!.Days.Count);
    }

    [Theory]
    [InlineData(null, "2026-11-29", Warsaw)]
    [InlineData("2026-11-23", null, Warsaw)]
    [InlineData("2026-11-29", "2026-11-23", Warsaw)]
    [InlineData("2026-01-01", "2027-01-02", Warsaw)] // 367 dni
    [InlineData("2026-11-23", "2026-11-29", null)]
    [InlineData("2026-11-23", "2026-11-29", "   ")]
    [InlineData("2026-11-23", "2026-11-29", "Mars/Olympus")]
    [InlineData("2026-11-23", "2026-11-29", "Central European Standard Time")]
    public async Task Summary_RejectsInvalidPeriodOrTimeZone(string? from, string? to, string? timeZone)
    {
        var result = await _service.GetSummaryAsync(
            from is null ? null : DateOnly.Parse(from, CultureInfo.InvariantCulture),
            to is null ? null : DateOnly.Parse(to, CultureInfo.InvariantCulture),
            timeZone,
            CancellationToken.None);

        Assert.Equal(StatisticsErrorType.Validation, result.Error!.Type);
        Assert.Empty(_repository.CompletionQueries);
    }

    private sealed class TestUser(Guid userId) : ICurrentUser
    {
        public Guid UserId { get; } = userId;
    }

    /// <summary>Zwraca przygotowane wiersze i zapamiętuje, o co pytał serwis.</summary>
    private sealed class FakeStatisticsRepository : IStatisticsRepository
    {
        public List<DailyTaskCompletions> Completions { get; } = [];

        public List<DailyFocus> Focus { get; } = [];

        public List<(Guid UserId, CalendarWindow Window, string TimeZone)> CompletionQueries { get; } = [];

        public List<(Guid UserId, CalendarWindow Window, string TimeZone)> FocusQueries { get; } = [];

        public Task<IReadOnlyList<DailyTaskCompletions>> GetCompletedTasksPerDayAsync(
            Guid userId, CalendarWindow window, string timeZone, CancellationToken cancellationToken)
        {
            CompletionQueries.Add((userId, window, timeZone));
            return Task.FromResult<IReadOnlyList<DailyTaskCompletions>>(Completions);
        }

        public Task<IReadOnlyList<DailyFocus>> GetFocusPerDayAsync(
            Guid userId, CalendarWindow window, string timeZone, CancellationToken cancellationToken)
        {
            FocusQueries.Add((userId, window, timeZone));
            return Task.FromResult<IReadOnlyList<DailyFocus>>(Focus);
        }
    }
}
