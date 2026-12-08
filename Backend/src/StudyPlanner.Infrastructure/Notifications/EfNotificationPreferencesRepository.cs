using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyPlanner.Application.Notifications;
using StudyPlanner.Domain.Notifications;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Notifications;

public sealed class EfNotificationPreferencesRepository(AppDbContext db) : INotificationPreferencesRepository
{
    public Task<NotificationPreferences?> GetByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Śledzone przez kontekst – NotificationPreferencesService zmienia je i zapisuje przez UpdateAsync.
        return db.NotificationPreferences.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
    }

    public async Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken)
    {
        db.NotificationPreferences.Add(preferences);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Zapominamy odrzucony wiersz, żeby kolejny odczyt pobrał ten zapisany w bazie przez inną kartę.
            db.ChangeTracker.Clear();
            throw new NotificationPreferencesAlreadyExistsException();
        }
    }

    public async Task UpdateAsync(NotificationPreferences preferences, CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
    }
}
