using StudyPlanner.Application.Common;

namespace StudyPlanner.Application.Notifications;

public sealed class NotificationService(INotificationRepository repository, ICurrentUser currentUser, TimeProvider timeProvider)
{
    private static readonly NotificationError NotFound = new(NotificationErrorType.NotFound, "Nie znaleziono powiadomienia.");

    public async Task<IReadOnlyList<NotificationDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var found = await repository.GetByUserAsync(currentUser.UserId, cancellationToken);
        return found.OrderByDescending(n => n.CreatedAt).Select(NotificationDto.From).ToList();
    }

    public async Task<IReadOnlyList<NotificationDto>> GetImportantAsync(int limit, CancellationToken cancellationToken)
    {
        var found = await repository.GetImportantByUserAsync(currentUser.UserId, limit, cancellationToken);
        return found.Select(NotificationDto.From).ToList();
    }

    public Task<int> GetUnreadCountAsync(CancellationToken cancellationToken) =>
        repository.CountUnreadAsync(currentUser.UserId, cancellationToken);

    public async Task<NotificationResult<bool>> MarkAsReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await repository.GetByIdAsync(id, currentUser.UserId, cancellationToken);
        if (notification is null)
        {
            return NotificationResult<bool>.Failure(NotFound);
        }

        if (notification.ReadAt is null)
        {
            notification.MarkAsRead(UtcNow());
            await repository.UpdateAsync(notification, cancellationToken);
        }

        return NotificationResult<bool>.Success(true);
    }

    public Task MarkAllAsReadAsync(CancellationToken cancellationToken) =>
        repository.MarkAllAsReadAsync(currentUser.UserId, UtcNow(), cancellationToken);

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}
