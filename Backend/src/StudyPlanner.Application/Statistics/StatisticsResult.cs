namespace StudyPlanner.Application.Statistics;

public enum StatisticsErrorType
{
    Validation,
}

public sealed record StatisticsError(StatisticsErrorType Type, string Message);

public sealed class StatisticsResult<T>
{
    private StatisticsResult(T? value, StatisticsError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public StatisticsError? Error { get; }

    public bool IsSuccess => Error is null;

    public static StatisticsResult<T> Success(T value) => new(value, null);

    public static StatisticsResult<T> Failure(StatisticsError error) => new(default, error);
}
