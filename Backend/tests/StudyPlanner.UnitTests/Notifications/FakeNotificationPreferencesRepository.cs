using StudyPlanner.Application.Notifications;
using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.UnitTests.Notifications;

/// <summary>Preferencje w pamięci. Encje są zmieniane w miejscu (jak śledzone przez EF), więc zapis tylko liczy wywołania.</summary>
internal sealed class FakeNotificationPreferencesRepository : INotificationPreferencesRepository
{
    public List<NotificationPreferences> Preferences { get; } = [];

    public int UpdateCalls { get; private set; }

    /// <summary>Wywoływane tuż przed dodaniem – do symulowania zapisu z innej karty.</summary>
    public Action? BeforeAdd { get; set; }

    public Task<NotificationPreferences?> GetByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Preferences.FirstOrDefault(p => p.UserId == userId));

    public Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken)
    {
        BeforeAdd?.Invoke();

        // Jak klucz główny user_id w bazie.
        if (Preferences.Any(p => p.UserId == preferences.UserId))
        {
            throw new NotificationPreferencesAlreadyExistsException();
        }

        Preferences.Add(preferences);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(NotificationPreferences preferences, CancellationToken cancellationToken)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }
}
