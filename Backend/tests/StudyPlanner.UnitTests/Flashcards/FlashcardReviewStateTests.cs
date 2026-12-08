using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.UnitTests.Flashcards;

public class FlashcardReviewStateTests
{
    private static readonly Guid FlashcardId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 8, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_SetsFieldsAndReviewTime()
    {
        var state = FlashcardReviewState.Create(FlashcardId, 1, 1, 2.5, Now.AddDays(1), Now);

        Assert.Equal(FlashcardId, state.FlashcardId);
        Assert.Equal(1, state.Repetitions);
        Assert.Equal(1, state.IntervalDays);
        Assert.Equal(2.5, state.EaseFactor);
        Assert.Equal(Now.AddDays(1), state.DueAt);
        Assert.Equal(Now, state.LastReviewedAt);
        Assert.Equal(Now, state.CreatedAt);
        Assert.Equal(Now, state.UpdatedAt);
        Assert.Equal(1, state.Version);
    }

    [Fact]
    public void Create_AllowsRepeatingInTheSameSession()
    {
        // „Nie wiem” – fiszka wraca jeszcze w tej sesji.
        var state = FlashcardReviewState.Create(FlashcardId, 0, 0, 2.18, Now, Now);

        Assert.Equal(0, state.IntervalDays);
        Assert.Equal(Now, state.DueAt);
    }

    [Fact]
    public void Reschedule_UpdatesScheduleReviewTimeAndVersion()
    {
        var state = FlashcardReviewState.Create(FlashcardId, 1, 1, 2.5, Now.AddDays(1), Now);
        var later = Now.AddDays(1).AddHours(2);

        state.Reschedule(2, 6, 2.5, later.AddDays(6), later);

        Assert.Equal(2, state.Repetitions);
        Assert.Equal(6, state.IntervalDays);
        Assert.Equal(later.AddDays(6), state.DueAt);
        Assert.Equal(later, state.LastReviewedAt);
        Assert.Equal(later, state.UpdatedAt);
        Assert.Equal(Now, state.CreatedAt);
        Assert.Equal(2, state.Version);
    }

    [Theory]
    [InlineData(-1, 1, 2.5)]
    [InlineData(0, -1, 2.5)]
    [InlineData(0, FlashcardReviewState.MaxIntervalDays + 1, 2.5)]
    [InlineData(0, 1, 1.29)]
    [InlineData(0, 1, double.NaN)]
    [InlineData(0, 1, double.PositiveInfinity)]
    public void Create_RejectsValuesOutsideRange(int repetitions, int intervalDays, double easeFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FlashcardReviewState.Create(FlashcardId, repetitions, intervalDays, easeFactor, Now.AddDays(1), Now));
    }

    [Fact]
    public void Create_AllowsRangeEdges()
    {
        var state = FlashcardReviewState.Create(
            FlashcardId, 0, FlashcardReviewState.MaxIntervalDays, FlashcardReviewState.MinEaseFactor, Now.AddDays(1), Now);

        Assert.Equal(FlashcardReviewState.MinEaseFactor, state.EaseFactor);
    }

    [Fact]
    public void Create_RejectsDueDateBeforeReview()
    {
        Assert.Throws<ArgumentException>(() => FlashcardReviewState.Create(FlashcardId, 1, 1, 2.5, Now.AddMinutes(-1), Now));
    }

    [Fact]
    public void Reschedule_RejectsInvalidValuesWithoutChangingState()
    {
        var state = FlashcardReviewState.Create(FlashcardId, 1, 1, 2.5, Now.AddDays(1), Now);

        Assert.Throws<ArgumentOutOfRangeException>(() => state.Reschedule(2, 6, 1.0, Now.AddDays(6), Now.AddDays(1)));

        Assert.Equal(1, state.Repetitions);
        Assert.Equal(1, state.Version);
    }

    [Fact]
    public void Create_RejectsNonUtcDates()
    {
        var local = new DateTime(2026, 12, 8, 18, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => FlashcardReviewState.Create(FlashcardId, 1, 1, 2.5, Now.AddDays(1), local));
        Assert.Throws<ArgumentException>(() => FlashcardReviewState.Create(FlashcardId, 1, 1, 2.5, local.AddDays(1), Now));
    }
}
