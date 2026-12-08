using StudyPlanner.Application.Calendar;
using StudyPlanner.Application.Common;
using StudyPlanner.Application.Notifications;
using StudyPlanner.Application.Schedules;
using StudyPlanner.Application.Users;
using StudyPlanner.Domain.Calendar;
using StudyPlanner.Domain.Notifications;
using StudyPlanner.Domain.Tasks;
using StudyPlanner.Domain.Users;
using StudyPlanner.UnitTests.Calendar;

namespace StudyPlanner.UnitTests.Notifications;

/// <summary>Jak preferencje użytkownika wpływają na generowanie przypomnień.</summary>
public class ReminderGenerationServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2027, 1, 10, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    private readonly FakeUserRepository _users = new();
    private readonly FakeTaskScheduleRepository _schedules = new();
    private readonly FakeCalendarEventRepository _events = new();
    private readonly FakeNotificationRepository _notifications = new();
    private readonly FakeNotificationPreferencesRepository _preferences = new();
    private readonly ReminderGenerationService _service;

    public ReminderGenerationServiceTests()
    {
        _users.ActiveIds.Add(UserId);
        _service = new ReminderGenerationService(
            _users, _schedules, _events, _notifications, _preferences, new FixedTimeProvider(new DateTimeOffset(Now)));
    }

    private TaskItem AddTask(int dueInDays, Guid? userId = null)
    {
        var task = TaskItem.Create(
            userId ?? UserId, Guid.NewGuid(), "Kolokwium", null, Today.AddDays(dueInDays), TaskPriority.Medium, TaskItemStatus.ToDo, Now);
        _schedules.Tasks.Add(new CalendarTask(task, "Harmonogram", AccessRole.Owner));
        return task;
    }

    private CalendarEvent AddEvent(int inDays, Guid? userId = null)
    {
        var day = Today.AddDays(inDays);
        var calendarEvent = CalendarEvent.Create(
            userId ?? UserId, "Wykład", null, "#16A34A", CalendarEventTime.AllDay(day, day), "UTC", RecurrenceFrequency.None, null, Now);
        _events.Events.Add(calendarEvent);
        return calendarEvent;
    }

    private void SavePreferences(Guid userId, bool taskEnabled, int taskDays, bool eventEnabled, int eventDays) =>
        _preferences.Preferences.Add(NotificationPreferences.Create(userId, taskEnabled, taskDays, eventEnabled, eventDays, Now));

    private bool HasReminderFor(TaskItem task) => _notifications.Notifications.Any(n => n.SourceKey == $"task:{task.Id}");

    private bool HasReminderFor(CalendarEvent calendarEvent) =>
        _notifications.Notifications.Any(n => n.SourceKey.StartsWith($"event:{calendarEvent.Id}:", StringComparison.Ordinal));

    [Fact]
    public async Task WithoutSavedPreferences_RemindsAboutTasksAndEventsThreeDaysAhead()
    {
        var taskIn3 = AddTask(3);
        var taskIn4 = AddTask(4);
        var eventIn3 = AddEvent(3);
        var eventIn4 = AddEvent(4);

        await _service.GenerateAsync(CancellationToken.None);

        Assert.True(HasReminderFor(taskIn3));
        Assert.False(HasReminderFor(taskIn4));
        Assert.True(HasReminderFor(eventIn3));
        Assert.False(HasReminderFor(eventIn4));
    }

    [Fact]
    public async Task TaskRemindersDisabled_SkipsTasksButStillRemindsAboutEvents()
    {
        SavePreferences(UserId, taskEnabled: false, taskDays: 3, eventEnabled: true, eventDays: 3);
        AddTask(1);
        AddTask(-1); // przeterminowane też nie
        var calendarEvent = AddEvent(1);

        await _service.GenerateAsync(CancellationToken.None);

        var notification = Assert.Single(_notifications.Notifications);
        Assert.Equal(NotificationType.UpcomingEvent, notification.Type);
        Assert.True(HasReminderFor(calendarEvent));
    }

    [Fact]
    public async Task EventRemindersDisabled_SkipsEventsButStillRemindsAboutTasks()
    {
        SavePreferences(UserId, taskEnabled: true, taskDays: 3, eventEnabled: false, eventDays: 3);
        var task = AddTask(1);
        AddEvent(1);

        await _service.GenerateAsync(CancellationToken.None);

        var notification = Assert.Single(_notifications.Notifications);
        Assert.Equal(NotificationType.UpcomingTask, notification.Type);
        Assert.True(HasReminderFor(task));
    }

    [Fact]
    public async Task UsesSeparateDaysBeforeForTasksAndEvents()
    {
        SavePreferences(UserId, taskEnabled: true, taskDays: 7, eventEnabled: true, eventDays: 1);
        var taskIn7 = AddTask(7);
        var taskIn8 = AddTask(8);
        var eventIn1 = AddEvent(1);
        var eventIn2 = AddEvent(2);

        await _service.GenerateAsync(CancellationToken.None);

        Assert.True(HasReminderFor(taskIn7));
        Assert.False(HasReminderFor(taskIn8));
        Assert.True(HasReminderFor(eventIn1));
        Assert.False(HasReminderFor(eventIn2));
    }

    [Fact]
    public async Task ZeroDaysBefore_RemindsOnlyOnTheDayAndAboutOverdueTasks()
    {
        SavePreferences(UserId, taskEnabled: true, taskDays: 0, eventEnabled: true, eventDays: 0);
        var overdue = AddTask(-2);
        var dueToday = AddTask(0);
        var dueTomorrow = AddTask(1);
        var eventToday = AddEvent(0);
        var eventTomorrow = AddEvent(1);

        await _service.GenerateAsync(CancellationToken.None);

        Assert.True(HasReminderFor(overdue));
        Assert.True(HasReminderFor(dueToday));
        Assert.False(HasReminderFor(dueTomorrow));
        Assert.True(HasReminderFor(eventToday));
        Assert.False(HasReminderFor(eventTomorrow));
    }

    [Fact]
    public async Task AppliesPreferencesOfEachUserSeparately()
    {
        _users.ActiveIds.Add(OtherUserId);
        SavePreferences(OtherUserId, taskEnabled: false, taskDays: 3, eventEnabled: false, eventDays: 3);
        var ownTask = AddTask(1);
        var otherTask = AddTask(1, OtherUserId);
        var otherEvent = AddEvent(1, OtherUserId);

        await _service.GenerateAsync(CancellationToken.None);

        Assert.True(HasReminderFor(ownTask));
        Assert.False(HasReminderFor(otherTask));
        Assert.False(HasReminderFor(otherEvent));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public List<Guid> ActiveIds { get; } = [];

        public Task<IReadOnlyList<Guid>> GetAllActiveIdsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Guid>>(ActiveIds.ToList());

        public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task AddAsync(User user, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>Zadania z terminem – filtruje po właścicielu i datach, jak repozytorium.</summary>
    private sealed class FakeTaskScheduleRepository : ICalendarScheduleRepository
    {
        public List<CalendarTask> Tasks { get; } = [];

        public Task<IReadOnlyList<CalendarTask>> GetTasksDueAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CalendarTask>>(
                Tasks.Where(t => t.Task.UserId == userId && t.Task.DueDate >= from && t.Task.DueDate <= to).ToList());

        public Task<IReadOnlyList<ScheduleWithAccess>> GetSchedulesAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    /// <summary>Tylko dodawanie z deduplikacją po (user_id, source_key), jak unikalny indeks w bazie.</summary>
    private sealed class FakeNotificationRepository : INotificationRepository
    {
        public List<Notification> Notifications { get; } = [];

        public Task<AddNotificationResult> AddAsync(Notification notification, CancellationToken cancellationToken)
        {
            if (Notifications.Any(n => n.UserId == notification.UserId && n.SourceKey == notification.SourceKey))
            {
                return Task.FromResult(AddNotificationResult.AlreadyExists);
            }

            Notifications.Add(notification);
            return Task.FromResult(AddNotificationResult.Added);
        }

        public Task<IReadOnlyList<Notification>> GetByUserAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Notification?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task UpdateAsync(Notification notification, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<Notification>> GetImportantByUserAsync(Guid userId, int limit, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> MarkAllAsReadAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
