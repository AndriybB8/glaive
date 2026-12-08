namespace StudyPlanner.Domain.Flashcards;

public class FlashcardDeck
{
    public const int NameMaxLength = 200;

    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid UploadedFileId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public int Version { get; private set; }

    private FlashcardDeck()
    {
    }

    public static FlashcardDeck Create(Guid ownerId, Guid uploadedFileId, string name, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsureValid(name);

        return new FlashcardDeck
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            UploadedFileId = uploadedFileId,
            Name = name,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
            Version = 1,
        };
    }

    public void Rename(string name, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsureValid(name);

        Name = name;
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

    private static void EnsureValid(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Nazwa talii może mieć maksymalnie {NameMaxLength} znaków.", nameof(name));
        }
    }
}
