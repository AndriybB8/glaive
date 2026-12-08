using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.Application.Notifications;

public interface INotificationPreferencesRepository
{
    /// <summary>Preferencje użytkownika albo null, gdy jeszcze niczego nie zapisał (obowiązują domyślne).</summary>
    Task<NotificationPreferences?> GetByUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Rzuca <see cref="NotificationPreferencesAlreadyExistsException"/>, gdy użytkownik ma już zapisane preferencje.</summary>
    Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken);

    Task UpdateAsync(NotificationPreferences preferences, CancellationToken cancellationToken);
}

/// <summary>
/// Rzucany przez repozytorium, gdy baza odrzuci dodanie preferencji, bo wiersz użytkownika już istnieje
/// (w EF Core: naruszenie klucza głównego). Zdarza się tylko przy pierwszym zapisie z dwóch kart naraz.
/// </summary>
public sealed class NotificationPreferencesAlreadyExistsException() : Exception("Preferencje powiadomień tego użytkownika już istnieją.");
