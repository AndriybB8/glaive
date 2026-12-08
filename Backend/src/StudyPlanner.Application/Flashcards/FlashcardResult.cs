namespace StudyPlanner.Application.Flashcards;

public enum FlashcardErrorType
{
    NotFound,
    Validation,
    Conflict,
    DailyLimitReached,
    GenerationFailed,
}

public sealed record FlashcardError(FlashcardErrorType Type, string Message);

public sealed class FlashcardResult<T>
{
    private FlashcardResult(T? value, FlashcardError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public FlashcardError? Error { get; }
    public bool IsSuccess => Error is null;

    public static FlashcardResult<T> Success(T value) => new(value, null);
    public static FlashcardResult<T> Failure(FlashcardError error) => new(default, error);
}
