namespace StudyPlanner.Application.Notifications;

/// <summary>
/// Jedyny błąd przy preferencjach to błąd walidacji (400). Nie ma NotFound – brak zapisu oznacza wartości domyślne –
/// ani Conflict – przy własnych preferencjach wygrywa ostatni zapis.
/// </summary>
public enum NotificationPreferencesErrorType
{
    Validation,
}

public sealed record NotificationPreferencesError(NotificationPreferencesErrorType Type, string Message);

public sealed class NotificationPreferencesResult<T>
{
    private NotificationPreferencesResult(T? value, NotificationPreferencesError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public NotificationPreferencesError? Error { get; }

    public bool IsSuccess => Error is null;

    public static NotificationPreferencesResult<T> Success(T value) => new(value, null);

    public static NotificationPreferencesResult<T> Failure(NotificationPreferencesError error) => new(default, error);
}
