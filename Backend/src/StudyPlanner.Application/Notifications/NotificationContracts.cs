using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.Application.Notifications;

public sealed record NotificationDto(Guid Id, NotificationType Type, string Message, bool IsImportant, DateTime CreatedAt, DateTime? ReadAt)
{
    public static NotificationDto From(Notification notification) =>
        new(notification.Id, notification.Type, notification.Message, notification.IsImportant, notification.CreatedAt, notification.ReadAt);
}
