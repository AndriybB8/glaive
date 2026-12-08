using StudyPlanner.Application.Calendar;
using StudyPlanner.Domain.Notifications;
using StudyPlanner.Domain.Tasks;
using StudyPlanner.Domain.Calendar;

namespace StudyPlanner.Application.Notifications;

/// <summary>
/// Generuje przypomnienia o zbliżających się terminach zadań i wystąpieniach wydarzeń, dla wszystkich aktywnych
/// użytkowników. Wołane cyklicznie przez ReminderBackgroundService. Dedup przez unikalny indeks (user_id, source_key)
/// w bazie – AddAsync po prostu zwraca AlreadyExists zamiast rzucać, gdy przypomnienie już istnieje.
/// O czym i ile dni wcześniej przypominać, decydują preferencje użytkownika (domyślne, gdy niczego nie zapisał).
/// </summary>
public sealed class ReminderGenerationService(
    Users.IUserRepository users,
    ICalendarScheduleRepository calendarSchedules,
    ICalendarEventRepository calendarEvents,
    INotificationRepository notifications,
    INotificationPreferencesRepository notificationPreferences,
    TimeProvider timeProvider)
{
    public async Task GenerateAsync(CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(utcNow);

        var userIds = await users.GetAllActiveIdsAsync(cancellationToken);

        foreach (var userId in userIds)
        {
            var saved = await notificationPreferences.GetByUserAsync(userId, cancellationToken);
            var preferences = saved is null ? NotificationPreferencesDto.Default : NotificationPreferencesDto.From(saved);

            if (preferences.TaskRemindersEnabled)
            {
                var until = today.AddDays(preferences.TaskReminderDaysBefore);
                await GenerateForTasksAsync(userId, until, utcNow, cancellationToken);
            }

            if (preferences.EventRemindersEnabled)
            {
                var window = CalendarWindow.For(today, today.AddDays(preferences.EventReminderDaysBefore), TimeZoneInfo.Utc);
                await GenerateForEventsAsync(userId, window, utcNow, cancellationToken);
            }
        }
    }

    private async Task GenerateForTasksAsync(Guid userId, DateOnly until, DateTime utcNow, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(utcNow);
        var dueTasks = await calendarSchedules.GetTasksDueAsync(userId, DateOnly.MinValue, until, cancellationToken);

        foreach (var due in dueTasks)
        {
            if (due.Task.Status == TaskItemStatus.Done)
            {
                continue;
            }

            var isOverdue = due.Task.DueDate < today;
            var isImportant = due.Task.Priority == TaskPriority.High || isOverdue;
            var message = isOverdue
                ? $"Zadanie \"{due.Task.Title}\" jest przeterminowane (termin: {due.Task.DueDate:dd.MM.yyyy})."
                : $"Zadanie \"{due.Task.Title}\" ma termin {due.Task.DueDate:dd.MM.yyyy}.";

            var notification = Notification.Create(
                userId, NotificationType.UpcomingTask, $"task:{due.Task.Id}", message, isImportant, utcNow);

            await notifications.AddAsync(notification, cancellationToken);
        }
    }

    private async Task GenerateForEventsAsync(Guid userId, CalendarWindow window, DateTime utcNow, CancellationToken cancellationToken)
    {
        var loaded = await calendarEvents.GetForWindowAsync(userId, window, cancellationToken);

        foreach (var item in CalendarService.EventItems(loaded, window))
        {
            var date = item.OccurrenceDate ?? item.StartDate ?? DateOnly.FromDateTime(item.StartsAt!.Value);
            var message = $"Wydarzenie \"{item.Title}\" odbędzie się {date:dd.MM.yyyy}.";

            var notification = Notification.Create(
                userId, NotificationType.UpcomingEvent, $"event:{item.Id}:{date:yyyy-MM-dd}", message, isImportant: false, utcNow);

            await notifications.AddAsync(notification, cancellationToken);
        }
    }
}
