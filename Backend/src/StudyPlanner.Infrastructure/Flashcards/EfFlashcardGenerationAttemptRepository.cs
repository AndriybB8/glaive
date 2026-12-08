using Microsoft.EntityFrameworkCore;
using StudyPlanner.Application.Flashcards;
using StudyPlanner.Domain.Flashcards;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Flashcards;

public sealed class EfFlashcardGenerationAttemptRepository(AppDbContext db) : IFlashcardGenerationAttemptRepository
{
    public Task<int> CountTodayAsync(Guid userId, DateOnly today, CancellationToken cancellationToken)
    {
        var start = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = start.AddDays(1);

        return db.FlashcardGenerationAttempts.CountAsync(a => a.UserId == userId && a.CreatedAt >= start && a.CreatedAt < end, cancellationToken);
    }

    public async Task AddAsync(FlashcardGenerationAttempt attempt, CancellationToken cancellationToken)
    {
        db.FlashcardGenerationAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);
    }
}
