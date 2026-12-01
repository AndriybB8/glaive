using StudyPlanner.Application.Common;
using StudyPlanner.Application.Notifications;
using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.UnitTests.Notifications;

public class NotificationServiceTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2027, 1, 10, 8, 0, 0, DateTimeKind.Utc);

    private readonly FakeNotificationRepository _repository = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(Now));
    private readonly TestUser _currentUser = new(OwnerId);
    private readonly NotificationService _service;

    public NotificationServiceTests()
    {
        _service = new NotificationService(_repository, _currentUser, _time);
    }

    private Notification AddNotification(Guid userId, string sourceKey = "task:1", bool isImportant = false) =>
        _repository.AddReturn(Notification.Create(userId, NotificationType.UpcomingTask, sourceKey, "Treść", isImportant, _time.GetUtcNow().UtcDateTime));

    [Fact]
    public async Task GetAll_ReturnsOnlyOwnNotificationsNewestFirst()
    {
        AddNotification(OwnerId, "task:1");
        _time.Advance(TimeSpan.FromMinutes(1));
        AddNotification(OwnerId, "task:2");
        AddNotification(OtherUserId, "task:3");

        var result = await _service.GetAllAsync(CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.True(result[0].CreatedAt > result[1].CreatedAt);
    }

    [Fact]
    public async Task GetUnreadCount_CountsOnlyUnreadForCurrentUser()
    {
        var read = AddNotification(OwnerId, "task:1");
        read.MarkAsRead(Now);
        AddNotification(OwnerId, "task:2");
        AddNotification(OtherUserId, "task:3");

        var count = await _service.GetUnreadCountAsync(CancellationToken.None);

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task MarkAsRead_SetsReadAt()
    {
        var notification = AddNotification(OwnerId);
        _time.Advance(TimeSpan.FromHours(1));

        var result = await _service.MarkAsReadAsync(notification.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Now.AddHours(1), notification.ReadAt);
    }

    [Fact]
    public async Task MarkAsRead_Twice_KeepsFirstTimestamp()
    {
        var notification = AddNotification(OwnerId);
        await _service.MarkAsReadAsync(notification.Id, CancellationToken.None);
        var first = notification.ReadAt;
        _time.Advance(TimeSpan.FromHours(1));

        await _service.MarkAsReadAsync(notification.Id, CancellationToken.None);

        Assert.Equal(first, notification.ReadAt);
    }

    [Fact]
    public async Task MarkAsRead_NotFound_ReturnsError()
    {
        var result = await _service.MarkAsReadAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(NotificationErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task MarkAsRead_OfAnotherUser_IsNotFound()
    {
        var notification = AddNotification(OtherUserId);

        var result = await _service.MarkAsReadAsync(notification.Id, CancellationToken.None);

        Assert.Equal(NotificationErrorType.NotFound, result.Error!.Type);
        Assert.Null(notification.ReadAt);
    }

    [Fact]
    public async Task MarkAllAsRead_MarksOnlyOwnUnread()
    {
        var ownUnread = AddNotification(OwnerId, "task:1");
        var ownRead = AddNotification(OwnerId, "task:2");
        ownRead.MarkAsRead(Now);
        var otherUnread = AddNotification(OtherUserId, "task:3");
        _time.Advance(TimeSpan.FromHours(1));

        await _service.MarkAllAsReadAsync(CancellationToken.None);

        Assert.Equal(Now.AddHours(1), ownUnread.ReadAt);
        Assert.Equal(Now, ownRead.ReadAt);
        Assert.Null(otherUnread.ReadAt);
    }

    [Fact]
    public async Task GetImportant_ReturnsOnlyImportantForCurrentUser()
    {
        AddNotification(OwnerId, "task:1", isImportant: true);
        AddNotification(OwnerId, "task:2", isImportant: false);
        AddNotification(OtherUserId, "task:3", isImportant: true);

        var result = await _service.GetImportantAsync(10, CancellationToken.None);

        Assert.Single(result);
        Assert.True(result[0].IsImportant);
    }

    private sealed class TestUser(Guid userId) : ICurrentUser
    {
        public Guid UserId { get; set; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now = _now.Add(by);
    }

    private sealed class FakeNotificationRepository : INotificationRepository
    {
        public List<Notification> Notifications { get; } = [];

        public Notification AddReturn(Notification notification)
        {
            Notifications.Add(notification);
            return notification;
        }

        public Task<IReadOnlyList<Notification>> GetImportantByUserAsync(Guid userId, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Notification>>(Notifications
                .Where(n => n.UserId == userId && n.IsImportant)
                .OrderByDescending(n => n.CreatedAt)
                .Take(limit)
                .ToList());

        public Task<IReadOnlyList<Notification>> GetByUserAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Notification>>(Notifications.Where(n => n.UserId == userId).ToList());

        public Task<Notification?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Notifications.FirstOrDefault(n => n.Id == id && n.UserId == userId));

        public Task<AddNotificationResult> AddAsync(Notification notification, CancellationToken cancellationToken)
        {
            if (Notifications.Any(n => n.UserId == notification.UserId && n.SourceKey == notification.SourceKey))
            {
                return Task.FromResult(AddNotificationResult.AlreadyExists);
            }

            Notifications.Add(notification);
            return Task.FromResult(AddNotificationResult.Added);
        }

        public Task UpdateAsync(Notification notification, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Notifications.Count(n => n.UserId == userId && n.ReadAt is null));

        public Task<int> MarkAllAsReadAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken)
        {
            var unread = Notifications.Where(n => n.UserId == userId && n.ReadAt is null).ToList();

            foreach (var notification in unread)
            {
                notification.MarkAsRead(utcNow);
            }

            return Task.FromResult(unread.Count);
        }
    }
}
