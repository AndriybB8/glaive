using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.UnitTests.Flashcards;

public class FlashcardReviewTests
{
    private static readonly Guid FlashcardId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 8, 18, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(true, 6, 2.5)]
    [InlineData(false, 0, 2.18)]
    public void Create_SetsFields(bool known, int intervalDays, double easeFactor)
    {
        var review = FlashcardReview.Create(FlashcardId, known, intervalDays, easeFactor, Now);

        Assert.NotEqual(Guid.Empty, review.Id);
        Assert.Equal(FlashcardId, review.FlashcardId);
        Assert.Equal(known, review.Known);
        Assert.Equal(intervalDays, review.IntervalDays);
        Assert.Equal(easeFactor, review.EaseFactor);
        Assert.Equal(Now, review.ReviewedAt);
    }

    [Theory]
    [InlineData(-1, 2.5)]
    [InlineData(FlashcardReviewState.MaxIntervalDays + 1, 2.5)]
    [InlineData(1, 1.29)]
    [InlineData(1, double.NaN)]
    public void Create_RejectsValuesOutsideRange(int intervalDays, double easeFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FlashcardReview.Create(FlashcardId, true, intervalDays, easeFactor, Now));
    }

    [Fact]
    public void Create_RejectsNonUtcDate()
    {
        var local = new DateTime(2026, 12, 8, 18, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => FlashcardReview.Create(FlashcardId, true, 1, 2.5, local));
    }
}
