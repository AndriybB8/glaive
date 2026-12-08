namespace StudyPlanner.Application.Flashcards;

public enum FlashcardStudyErrorType
{
    /// <summary>400</summary>
    Validation,

    /// <summary>404 – talia albo fiszka nie istnieje lub należy do kogoś innego.</summary>
    NotFound,

    /// <summary>409 – fiszkę równocześnie oceniano w innej karcie i ponowna próba też się nie udała.</summary>
    Conflict,
}

public sealed record FlashcardStudyError(FlashcardStudyErrorType Type, string Message);

public sealed class FlashcardStudyResult<T>
{
    private FlashcardStudyResult(T? value, FlashcardStudyError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public FlashcardStudyError? Error { get; }

    public bool IsSuccess => Error is null;

    public static FlashcardStudyResult<T> Success(T value) => new(value, null);

    public static FlashcardStudyResult<T> Failure(FlashcardStudyError error) => new(default, error);
}
