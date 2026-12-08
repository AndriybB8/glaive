using StudyPlanner.Domain.Flashcards;

namespace StudyPlanner.Application.Flashcards;

public interface IFlashcardGenerationAttemptRepository
{
    Task<int> CountTodayAsync(Guid userId, DateOnly today, CancellationToken cancellationToken);

    Task AddAsync(FlashcardGenerationAttempt attempt, CancellationToken cancellationToken);
}
