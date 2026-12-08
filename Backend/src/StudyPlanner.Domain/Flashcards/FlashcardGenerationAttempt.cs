namespace StudyPlanner.Domain.Flashcards;

public class FlashcardGenerationAttempt
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private FlashcardGenerationAttempt()
    {
    }

    public static FlashcardGenerationAttempt Create(Guid userId, DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Data musi być w UTC.", nameof(utcNow));
        }

        return new FlashcardGenerationAttempt
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = utcNow,
        };
    }
}
