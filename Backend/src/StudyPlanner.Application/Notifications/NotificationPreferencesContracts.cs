using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.Application.Notifications;

/// <summary>
/// Preferencje powiadomień: o czym przypominać i ile dni przed terminem.
/// <paramref name="IsDefault"/> = użytkownik niczego jeszcze nie zapisał i dostaje wartości domyślne.
/// </summary>
public sealed record NotificationPreferencesDto(
    bool TaskRemindersEnabled,
    int TaskReminderDaysBefore,
    bool EventRemindersEnabled,
    int EventReminderDaysBefore,
    bool IsDefault)
{
    public static readonly NotificationPreferencesDto Default = new(
        NotificationPreferences.DefaultRemindersEnabled,
        NotificationPreferences.DefaultDaysBefore,
        NotificationPreferences.DefaultRemindersEnabled,
        NotificationPreferences.DefaultDaysBefore,
        IsDefault: true);

    public static NotificationPreferencesDto From(NotificationPreferences preferences) =>
        new(
            preferences.TaskRemindersEnabled,
            preferences.TaskReminderDaysBefore,
            preferences.EventRemindersEnabled,
            preferences.EventReminderDaysBefore,
            IsDefault: false);
}

/// <summary>
/// Pełny zestaw preferencji (PUT zastępuje całość). Pola są opcjonalne, żeby brak wartości
/// dało się zgłosić czytelnym komunikatem walidacji.
/// </summary>
public sealed record UpdateNotificationPreferencesRequest(
    bool? TaskRemindersEnabled,
    int? TaskReminderDaysBefore,
    bool? EventRemindersEnabled,
    int? EventReminderDaysBefore);
