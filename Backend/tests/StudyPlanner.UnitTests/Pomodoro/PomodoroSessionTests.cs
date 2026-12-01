using StudyPlanner.Domain.Pomodoro;

namespace StudyPlanner.UnitTests.Pomodoro;

public class PomodoroSessionTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime EndedAt = Now.AddMinutes(-1);

    [Fact]
    public void Create_SetsFields()
    {
        var session = PomodoroSession.Create(UserId, EndedAt, 1500, Now);

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal(UserId, session.UserId);
        Assert.Equal(EndedAt, session.EndedAt);
        Assert.Equal(1500, session.DurationSeconds);
        Assert.Equal(Now, session.CreatedAt);
    }

    [Theory]
    [InlineData(PomodoroSession.MinDurationSeconds)]
    [InlineData(PomodoroSession.MaxDurationSeconds)]
    public void Create_AllowsDurationOnRangeEdges(int seconds)
    {
        Assert.Equal(seconds, PomodoroSession.Create(UserId, EndedAt, seconds, Now).DurationSeconds);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    [InlineData(PomodoroSession.MaxDurationSeconds + 1)]
    public void Create_RejectsDurationOutsideRange(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PomodoroSession.Create(UserId, EndedAt, seconds, Now));
    }

    [Fact]
    public void MaxDuration_IsLongestWorkPhase()
    {
        Assert.Equal(PomodoroSettings.MaxWorkMinutes * 60, PomodoroSession.MaxDurationSeconds);
    }

    [Fact]
    public void Create_RejectsNonUtcDates()
    {
        var local = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => PomodoroSession.Create(UserId, local, 1500, Now));
        Assert.Throws<ArgumentException>(() => PomodoroSession.Create(UserId, EndedAt, 1500, local));
    }
}
