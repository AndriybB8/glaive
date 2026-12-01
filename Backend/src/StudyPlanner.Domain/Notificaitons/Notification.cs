namespace StudyPlanner.Domain.Notifications;

public enum NotificationType
{
    UpcomingTask,
    UpcomingEvent,
}

public class Notification
{
    public const int SourceKeyMaxLength = 200;
    public const int MessageMaxLength = 500;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }
    public string SourceKey { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;

    public bool IsImportant { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? ReadAt { get; private set; }

    private Notification()
    {
    }

    public static Notification Create(Guid userId, NotificationType type, string sourceKey, string message, bool isImportant, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsureValid(type, sourceKey, message);

        return new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            SourceKey = sourceKey,
            Message = message,
            IsImportant = isImportant,
            CreatedAt = utcNow,
            ReadAt = null,
        };
    }

    public void MarkAsRead(DateTime utcNow)
    {
        EnsureUtc(utcNow);
        ReadAt ??= utcNow;
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Data musi być w UTC.", nameof(value));
    }

    private static void EnsureValid(NotificationType type, string sourceKey, string message)
    {
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type));

        ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);

        if (sourceKey.Length > SourceKeyMaxLength)
            throw new ArgumentException($"Klucz źródłowy może mieć maksymalnie {SourceKeyMaxLength} znaków.", nameof(sourceKey));

        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        if (message.Length > MessageMaxLength)
            throw new ArgumentException($"Treść może mieć maksymalnie {MessageMaxLength} znaków.", nameof(message));
    }
}
