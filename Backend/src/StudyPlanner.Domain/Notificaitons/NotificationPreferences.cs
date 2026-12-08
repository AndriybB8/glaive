namespace StudyPlanner.Domain.Notifications;

/// <summary>
/// Preferencje powiadomień – jeden zestaw na użytkownika (kluczem jest <see cref="UserId"/>).
/// Określają, o czym przypominać (zadania, wydarzenia) i ile dni przed terminem.
/// Dopóki użytkownik nic nie zapisze, preferencji nie ma w bazie i obowiązują wartości domyślne.
/// Wszystkie daty są w UTC.
/// </summary>
public class NotificationPreferences
{
    public const bool DefaultRemindersEnabled = true;
    public const int DefaultDaysBefore = 3;

    /// <summary>0 – przypomnienie dopiero w dniu terminu.</summary>
    public const int MinDaysBefore = 0;
    public const int MaxDaysBefore = 14;

    /// <summary>Właściciel preferencji i zarazem klucz główny. W bazie: klucz obcy do tabeli users.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Czy przypominać o zbliżających się terminach zadań.</summary>
    public bool TaskRemindersEnabled { get; private set; }

    /// <summary>Ile dni przed terminem zadania pojawia się przypomnienie.</summary>
    public int TaskReminderDaysBefore { get; private set; }

    /// <summary>Czy przypominać o zbliżających się wydarzeniach z kalendarza.</summary>
    public bool EventRemindersEnabled { get; private set; }

    /// <summary>Ile dni przed wydarzeniem pojawia się przypomnienie.</summary>
    public int EventReminderDaysBefore { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    // Wymagany przez EF Core.
    private NotificationPreferences()
    {
    }

    public static NotificationPreferences Create(
        Guid userId,
        bool taskRemindersEnabled,
        int taskReminderDaysBefore,
        bool eventRemindersEnabled,
        int eventReminderDaysBefore,
        DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsureValid(taskReminderDaysBefore, eventReminderDaysBefore);

        return new NotificationPreferences
        {
            UserId = userId,
            TaskRemindersEnabled = taskRemindersEnabled,
            TaskReminderDaysBefore = taskReminderDaysBefore,
            EventRemindersEnabled = eventRemindersEnabled,
            EventReminderDaysBefore = eventReminderDaysBefore,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
        };
    }

    public void Update(
        bool taskRemindersEnabled,
        int taskReminderDaysBefore,
        bool eventRemindersEnabled,
        int eventReminderDaysBefore,
        DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsureValid(taskReminderDaysBefore, eventReminderDaysBefore);

        TaskRemindersEnabled = taskRemindersEnabled;
        TaskReminderDaysBefore = taskReminderDaysBefore;
        EventRemindersEnabled = eventRemindersEnabled;
        EventReminderDaysBefore = eventReminderDaysBefore;
        UpdatedAt = utcNow;
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Data musi być w UTC.", nameof(value));
        }
    }

    private static void EnsureValid(int taskReminderDaysBefore, int eventReminderDaysBefore)
    {
        if (taskReminderDaysBefore < MinDaysBefore || taskReminderDaysBefore > MaxDaysBefore)
        {
            throw new ArgumentException(
                $"Przypomnienie o zadaniach może być od {MinDaysBefore} do {MaxDaysBefore} dni wcześniej.",
                nameof(taskReminderDaysBefore));
        }

        if (eventReminderDaysBefore < MinDaysBefore || eventReminderDaysBefore > MaxDaysBefore)
        {
            throw new ArgumentException(
                $"Przypomnienie o wydarzeniach może być od {MinDaysBefore} do {MaxDaysBefore} dni wcześniej.",
                nameof(eventReminderDaysBefore));
        }
    }
}
