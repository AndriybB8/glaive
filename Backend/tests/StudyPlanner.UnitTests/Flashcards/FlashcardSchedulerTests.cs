using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.UnitTests.Flashcards;

public class FlashcardSchedulerTests
{
    private static readonly Guid FlashcardId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 8, 18, 0, 0, DateTimeKind.Utc);

    /// <summary>Kolejne odpowiedzi tak, jak zapisuje je serwis: nowy stan albo przeliczenie istniejącego.</summary>
    private static (FlashcardReviewState State, FlashcardSchedule Last) Answer(params bool[] answers)
    {
        FlashcardReviewState? state = null;
        FlashcardSchedule? last = null;
        var now = Now;

        foreach (var known in answers)
        {
            last = FlashcardScheduler.Next(state, known, now);

            if (state is null)
            {
                state = FlashcardReviewState.Create(FlashcardId, last.Repetitions, last.IntervalDays, last.EaseFactor, last.DueAt, now);
            }
            else
            {
                state.Reschedule(last.Repetitions, last.IntervalDays, last.EaseFactor, last.DueAt, now);
            }

            now = last.DueAt.AddHours(1);
        }

        return (state!, last!);
    }

    [Fact]
    public void NewCard_Known_IsRepeatedNextDay()
    {
        var next = FlashcardScheduler.Next(null, known: true, Now);

        Assert.Equal(new FlashcardSchedule(1, 1, 2.5, Now.AddDays(1)), next);
    }

    [Fact]
    public void NewCard_Unknown_ReturnsInTheSameSessionAndLowersEase()
    {
        var next = FlashcardScheduler.Next(null, known: false, Now);

        Assert.Equal(new FlashcardSchedule(0, 0, 2.18, Now), next);
    }

    [Fact]
    public void Known_GrowsIntervalsLikeSm2()
    {
        var schedules = Enumerable.Range(1, 5).Select(count => Answer(Enumerable.Repeat(true, count).ToArray()).Last).ToList();

        // 1, 6, potem × 2,5 (37,5 → 38); łatwość bez zmian.
        Assert.Equal([1, 6, 15, 38, 95], schedules.Select(s => s.IntervalDays));
        Assert.All(schedules, s => Assert.Equal(2.5, s.EaseFactor));
    }

    [Fact]
    public void Unknown_AfterLearning_StartsOverButKeepsLowerEase()
    {
        var (state, last) = Answer(true, true, true, false);

        Assert.Equal(0, last.Repetitions);
        Assert.Equal(0, last.IntervalDays);
        Assert.Equal(2.18, last.EaseFactor);
        Assert.Equal(state.LastReviewedAt, last.DueAt);
    }

    [Fact]
    public void Unknown_Repeatedly_StopsAtMinimumEase()
    {
        var (_, last) = Answer(false, false, false, false, false, false);

        // 2,5 → 2,18 → 1,86 → 1,54 → 1,3 (zamiast 1,22) → 1,3.
        Assert.Equal(FlashcardReviewState.MinEaseFactor, last.EaseFactor);
    }

    [Fact]
    public void Known_AfterForgetting_GrowsWithLowerEase()
    {
        // Po „nie wiem” od nowa: 1 dzień, 6 dni, potem 6 × 2,18 = 13.
        var intervals = new[]
        {
            Answer(true, true, false, true).Last.IntervalDays,
            Answer(true, true, false, true, true).Last.IntervalDays,
            Answer(true, true, false, true, true, true).Last.IntervalDays,
        };

        Assert.Equal([1, 6, 13], intervals);
    }

    [Fact]
    public void Known_AlwaysExtendsInterval()
    {
        // Przy najniższej łatwości 1 × 1,3 zaokrągla się do 1 – odstęp i tak rośnie.
        var state = FlashcardReviewState.Create(FlashcardId, 2, 1, FlashcardReviewState.MinEaseFactor, Now.AddDays(1), Now);

        var next = FlashcardScheduler.Next(state, known: true, Now.AddDays(1));

        Assert.Equal(2, next.IntervalDays);
    }

    [Fact]
    public void Known_IntervalIsCappedAtMaximum()
    {
        var state = FlashcardReviewState.Create(FlashcardId, 10, 3000, 2.5, Now.AddDays(3000), Now);

        var next = FlashcardScheduler.Next(state, known: true, Now.AddDays(3000));

        Assert.Equal(FlashcardReviewState.MaxIntervalDays, next.IntervalDays);
    }

    [Fact]
    public void Next_RejectsNonUtcDate()
    {
        var local = new DateTime(2026, 12, 8, 18, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => FlashcardScheduler.Next(null, true, local));
    }
}
