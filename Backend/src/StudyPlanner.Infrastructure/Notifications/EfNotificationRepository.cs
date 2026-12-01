using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyPlanner.Application.Notifications;
using StudyPlanner.Domain.Notifications;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Notifications;

public sealed class EfNotificationRepository(AppDbContext db) : INotificationRepository
{
    public async Task<IReadOnlyList<Notification>> GetByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Notifications.AsNoTracking().Where(n => n.UserId == userId).ToListAsync(cancellationToken);

    public Task<Notification?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);

    public async Task<AddNotificationResult> AddAsync(Notification notification, CancellationToken cancellationToken)
    {
        db.Notifications.Add(notification);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return AddNotificationResult.Added;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return AddNotificationResult.AlreadyExists;
        }
    }

    public async Task<IReadOnlyList<Notification>> GetImportantByUserAsync(Guid userId, int limit, CancellationToken cancellationToken) =>
        await db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId && n.IsImportant)
            .OrderByDescending(n => n.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, cancellationToken);

    public Task<int> MarkAllAsReadAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken) =>
        db.Notifications
            .Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.ReadAt, utcNow), cancellationToken);

    public async Task UpdateAsync(Notification notification, CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);
}
