using StudyPlanner.Application.Common;
using StudyPlanner.Application.Pomodoro;
using StudyPlanner.Domain.Pomodoro;

namespace StudyPlanner.UnitTests.Pomodoro;

public class PomodoroSessionServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeSessionRepository _sessions = new();
    private readonly PomodoroSessionService _service;

    public PomodoroSessionServiceTests()
    {
        _service = new PomodoroSessionService(_sessions, new TestUser(UserId), new FixedTimeProvider(Now));
    }

    private Task<PomodoroSessionResult<RecordedPomodoroSession>> RecordAsync(DateTime? endedAt, int? durationSeconds) =>
        _service.RecordAsync(new RecordPomodoroSessionRequest(endedAt, durationSeconds), CancellationToken.None);

    [Fact]
    public async Task Record_NewSession_IsCreatedForCurrentUser()
    {
        var endedAt = Now.AddSeconds(-5);

        var result = await RecordAsync(endedAt, 1500);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Created);
        Assert.Equal(endedAt, result.Value.Session.EndedAt);
        Assert.Equal(1500, result.Value.Session.DurationSeconds);
        var stored = Assert.Single(_sessions.Items);
        Assert.Equal(UserId, stored.UserId);
        Assert.Equal(Now, stored.CreatedAt);
    }

    [Fact]
    public async Task Record_SameSessionAgain_ReturnsStoredOneWithoutDuplicate()
    {
        var endedAt = Now.AddSeconds(-5);
        var first = await RecordAsync(endedAt, 1500);

        // Druga karta wysyła tę samą sesję (ta sama chwila końca).
        var second = await RecordAsync(endedAt, 1499);

        Assert.True(second.IsSuccess);
        Assert.False(second.Value!.Created);
        Assert.Equal(first.Value!.Session, second.Value.Session);
        Assert.Single(_sessions.Items);
    }

    [Fact]
    public async Task Record_ConvertsTimeWithOffsetToUtc()
    {
        var local = Now.AddMinutes(-10).ToLocalTime();

        var result = await RecordAsync(local, 1500);

        Assert.Equal(DateTimeKind.Utc, result.Value!.Session.EndedAt.Kind);
        Assert.Equal(Now.AddMinutes(-10), result.Value.Session.EndedAt);
    }

    [Theory]
    [InlineData(PomodoroSessionService.MinRecordedSeconds)]
    [InlineData(PomodoroSession.MaxDurationSeconds)]
    public async Task Record_AllowsDurationOnRangeEdges(int seconds)
    {
        Assert.True((await RecordAsync(Now, seconds)).IsSuccess);
    }

    [Fact]
    public async Task Record_AllowsSmallClockSkewAndUpTo24HoursBack()
    {
        Assert.True((await RecordAsync(Now.Add(PomodoroSessionService.MaxClockSkew), 1500)).IsSuccess);
        Assert.True((await RecordAsync(Now - PomodoroSessionService.MaxAge, 1500)).IsSuccess);
    }

    public static TheoryData<DateTime?, int?> InvalidRequests => new()
    {
        { null, 1500 },
        { new DateTime(2026, 12, 1, 11, 0, 0, DateTimeKind.Unspecified), 1500 },
        { Now, null },
        { Now, PomodoroSessionService.MinRecordedSeconds - 1 },
        { Now, PomodoroSession.MaxDurationSeconds + 1 },
        { Now.Add(PomodoroSessionService.MaxClockSkew).AddSeconds(1), 1500 },
        { (Now - PomodoroSessionService.MaxAge).AddSeconds(-1), 1500 },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Record_RejectsInvalidSession(DateTime? endedAt, int? durationSeconds)
    {
        var result = await RecordAsync(endedAt, durationSeconds);

        Assert.Equal(PomodoroSessionErrorType.Validation, result.Error!.Type);
        Assert.Empty(_sessions.Items);
    }

    private sealed class TestUser(Guid userId) : ICurrentUser
    {
        public Guid UserId { get; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>Jak baza: unikalne (user_id, ended_at).</summary>
    private sealed class FakeSessionRepository : IPomodoroSessionRepository
    {
        public List<PomodoroSession> Items { get; } = [];

        public Task<bool> AddAsync(PomodoroSession session, CancellationToken cancellationToken)
        {
            if (Items.Any(s => s.UserId == session.UserId && s.EndedAt == session.EndedAt))
            {
                return Task.FromResult(false);
            }

            Items.Add(session);
            return Task.FromResult(true);
        }

        public Task<PomodoroSession?> GetByEndAsync(Guid userId, DateTime endedAt, CancellationToken cancellationToken) =>
            Task.FromResult(Items.FirstOrDefault(s => s.UserId == userId && s.EndedAt == endedAt));
    }
}
