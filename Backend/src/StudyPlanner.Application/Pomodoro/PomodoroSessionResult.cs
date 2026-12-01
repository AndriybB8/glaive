namespace StudyPlanner.Application.Pomodoro;

public enum PomodoroSessionErrorType
{
    Validation,
}

public sealed record PomodoroSessionError(PomodoroSessionErrorType Type, string Message);

public sealed class PomodoroSessionResult<T>
{
    private PomodoroSessionResult(T? value, PomodoroSessionError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public PomodoroSessionError? Error { get; }

    public bool IsSuccess => Error is null;

    public static PomodoroSessionResult<T> Success(T value) => new(value, null);

    public static PomodoroSessionResult<T> Failure(PomodoroSessionError error) => new(default, error);
}
