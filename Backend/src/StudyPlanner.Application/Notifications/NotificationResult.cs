namespace StudyPlanner.Application.Notifications;

public enum NotificationErrorType
{
    NotFound,
}

public sealed record NotificationError(NotificationErrorType Type, string Message);

public sealed class NotificationResult<T>
{
    private NotificationResult(T? value, NotificationError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public NotificationError? Error { get; }
    public bool IsSuccess => Error is null;

    public static NotificationResult<T> Success(T value) => new(value, null);
    public static NotificationResult<T> Failure(NotificationError error) => new(default, error);
}
