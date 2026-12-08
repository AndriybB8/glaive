namespace StudyPlanner.Domain.Flashcards;

public class Flashcard
{
    public const int QuestionMaxLength = 500;
    public const int AnswerMaxLength = 1000;

    public Guid Id { get; private set; }
    public Guid DeckId { get; private set; }
    public string Question { get; private set; } = string.Empty;
    public string Answer { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public int Version { get; private set; }

    private Flashcard()
    {
    }

    public static Flashcard Create(Guid deckId, string question, string answer, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsureValid(question, answer);

        return new Flashcard
        {
            Id = Guid.NewGuid(),
            DeckId = deckId,
            Question = question,
            Answer = answer,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
            Version = 1,
        };
    }

    public void Update(string question, string answer, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsureValid(question, answer);

        Question = question;
        Answer = answer;
        UpdatedAt = utcNow;
        Version++;
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Data musi być w UTC.", nameof(value));
        }
    }

    private static void EnsureValid(string question, string answer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);

        if (question.Length > QuestionMaxLength)
        {
            throw new ArgumentException($"Pytanie może mieć maksymalnie {QuestionMaxLength} znaków.", nameof(question));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(answer);

        if (answer.Length > AnswerMaxLength)
        {
            throw new ArgumentException($"Odpowiedź może mieć maksymalnie {AnswerMaxLength} znaków.", nameof(answer));
        }
    }
}
