using StudyPlanner.Application.Common;
using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.Application.Notifications;

public sealed class NotificationPreferencesService(
    INotificationPreferencesRepository repository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Zapisane preferencje użytkownika, a gdy jeszcze ich nie ma – wartości domyślne (bez zapisu do bazy).</summary>
    public async Task<NotificationPreferencesDto> GetAsync(CancellationToken cancellationToken)
    {
        var preferences = await repository.GetByUserAsync(currentUser.UserId, cancellationToken);

        return preferences is null ? NotificationPreferencesDto.Default : NotificationPreferencesDto.From(preferences);
    }

    /// <summary>Zapisuje preferencje: przy pierwszym zapisie je tworzy, potem nadpisuje.</summary>
    public async Task<NotificationPreferencesResult<NotificationPreferencesDto>> UpdateAsync(
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        if (Validate(request) is { } error)
        {
            return NotificationPreferencesResult<NotificationPreferencesDto>.Failure(error);
        }

        var taskEnabled = request.TaskRemindersEnabled!.Value;
        var taskDaysBefore = request.TaskReminderDaysBefore!.Value;
        var eventEnabled = request.EventRemindersEnabled!.Value;
        var eventDaysBefore = request.EventReminderDaysBefore!.Value;

        var preferences = await repository.GetByUserAsync(currentUser.UserId, cancellationToken);

        if (preferences is null)
        {
            var created = NotificationPreferences.Create(
                currentUser.UserId, taskEnabled, taskDaysBefore, eventEnabled, eventDaysBefore, UtcNow());

            try
            {
                await repository.AddAsync(created, cancellationToken);
                return NotificationPreferencesResult<NotificationPreferencesDto>.Success(NotificationPreferencesDto.From(created));
            }
            catch (NotificationPreferencesAlreadyExistsException)
            {
                // Pierwszy zapis z dwóch kart naraz – ten zapis nadpisuje preferencje utworzone przed chwilą przez drugą kartę.
                preferences = await repository.GetByUserAsync(currentUser.UserId, cancellationToken)
                    ?? throw new InvalidOperationException("Preferencje powiadomień zniknęły zaraz po utworzeniu.");
            }
        }

        // Zapis bez zmian (np. „Zapisz” bez edycji) nie zmienia daty modyfikacji.
        if (preferences.TaskRemindersEnabled == taskEnabled
            && preferences.TaskReminderDaysBefore == taskDaysBefore
            && preferences.EventRemindersEnabled == eventEnabled
            && preferences.EventReminderDaysBefore == eventDaysBefore)
        {
            return NotificationPreferencesResult<NotificationPreferencesDto>.Success(NotificationPreferencesDto.From(preferences));
        }

        preferences.Update(taskEnabled, taskDaysBefore, eventEnabled, eventDaysBefore, UtcNow());
        await repository.UpdateAsync(preferences, cancellationToken);

        return NotificationPreferencesResult<NotificationPreferencesDto>.Success(NotificationPreferencesDto.From(preferences));
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    private static NotificationPreferencesError? Validate(UpdateNotificationPreferencesRequest request)
    {
        const int min = NotificationPreferences.MinDaysBefore;
        const int max = NotificationPreferences.MaxDaysBefore;

        if (request.TaskRemindersEnabled is null)
        {
            return Invalid("Podaj, czy przypominać o zadaniach.");
        }

        if (request.TaskReminderDaysBefore is not { } taskDays)
        {
            return Invalid("Podaj, ile dni wcześniej przypominać o zadaniach.");
        }

        if (taskDays is < min or > max)
        {
            return Invalid($"Przypomnienie o zadaniach może być od {min} do {max} dni wcześniej.");
        }

        if (request.EventRemindersEnabled is null)
        {
            return Invalid("Podaj, czy przypominać o wydarzeniach.");
        }

        if (request.EventReminderDaysBefore is not { } eventDays)
        {
            return Invalid("Podaj, ile dni wcześniej przypominać o wydarzeniach.");
        }

        if (eventDays is < min or > max)
        {
            return Invalid($"Przypomnienie o wydarzeniach może być od {min} do {max} dni wcześniej.");
        }

        return null;
    }

    private static NotificationPreferencesError Invalid(string message) => new(NotificationPreferencesErrorType.Validation, message);
}
