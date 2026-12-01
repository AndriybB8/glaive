namespace StudyPlanner.Domain.Pomodoro;

/// <summary>
/// Ukończona sesja pracy w timerze Pomodoro – do statystyk czasu nauki. Przerwy się nie zapisują.
/// Zapisuje ją przeglądarka po końcu fazy pracy; ta sama sesja z kilku kart ma tę samą chwilę końca
/// (<see cref="EndedAt"/>), więc baza przyjmuje ją raz (unikalne user_id + ended_at). Daty są w UTC.
/// </summary>
public class PomodoroSession
{
    public const int MinDurationSeconds = 1;

    /// <summary>Najdłuższa sesja – tyle, ile najdłuższa faza pracy w ustawieniach.</summary>
    public const int MaxDurationSeconds = PomodoroSettings.MaxWorkMinutes * 60;

    public Guid Id { get; private set; }

    /// <summary>Kto pracował. W bazie: klucz obcy do tabeli users.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Kiedy sesja się skończyła (UTC). Według tego dnia sesja trafia do statystyk.</summary>
    public DateTime EndedAt { get; private set; }

    /// <summary>Czas pracy w sekundach – bez pauz (przy pominięciu fazy: tyle, ile faktycznie minęło).</summary>
    public int DurationSeconds { get; private set; }

    public DateTime CreatedAt { get; private set; }

    // Wymagany przez EF Core.
    private PomodoroSession()
    {
    }

    public static PomodoroSession Create(Guid userId, DateTime endedAt, int durationSeconds, DateTime utcNow)
    {
        EnsureUtc(endedAt, nameof(endedAt));
        EnsureUtc(utcNow, nameof(utcNow));

        if (durationSeconds < MinDurationSeconds || durationSeconds > MaxDurationSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(durationSeconds),
                $"Czas sesji musi mieścić się w zakresie {MinDurationSeconds}–{MaxDurationSeconds} s.");
        }

        return new PomodoroSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EndedAt = endedAt,
            DurationSeconds = durationSeconds,
            CreatedAt = utcNow,
        };
    }

    private static void EnsureUtc(DateTime value, string paramName)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Data musi być w UTC.", paramName);
        }
    }
}
