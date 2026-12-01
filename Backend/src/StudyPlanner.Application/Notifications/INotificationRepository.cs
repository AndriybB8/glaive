using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.Application.Notifications;

public interface INotificationRepository
{
    Task<IReadOnlyList<Notification>> GetByUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<Notification?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<AddNotificationResult> AddAsync(Notification notification, CancellationToken cancellationToken);
    Task UpdateAsync(Notification notification, CancellationToken cancellationToken);
    Task<IReadOnlyList<Notification>> GetImportantByUserAsync(Guid userId, int limit, CancellationToken cancellationToken);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken);
    Task<int> MarkAllAsReadAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken);
}

public enum AddNotificationResult
{
    Added,
    AlreadyExists,
}
