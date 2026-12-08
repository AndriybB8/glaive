using StudyPlanner.Application.Common;
using StudyPlanner.Application.Notifications;
using StudyPlanner.Domain.Notifications;

namespace StudyPlanner.UnitTests.Notifications;

public class NotificationPreferencesServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly FakeNotificationPreferencesRepository _repository = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 1, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly NotificationPreferencesService _service;

    public NotificationPreferencesServiceTests()
    {
        _service = new NotificationPreferencesService(_repository, new TestUser(UserId), _time);
    }

    private static UpdateNotificationPreferencesRequest Request(
        bool? taskEnabled = true,
        int? taskDays = 1,
        bool? eventEnabled = false,
        int? eventDays = 7) =>
        new(taskEnabled, taskDays, eventEnabled, eventDays);

    [Fact]
    public async Task Get_WithoutSavedPreferences_ReturnsDefaultsWithoutSaving()
    {
        var preferences = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(new NotificationPreferencesDto(true, 3, true, 3, IsDefault: true), preferences);
        Assert.Empty(_repository.Preferences);
    }

    [Fact]
    public async Task Get_ReturnsSavedPreferences()
    {
        _repository.Preferences.Add(NotificationPreferences.Create(UserId, false, 0, true, 14, DateTime.UtcNow));

        var preferences = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(new NotificationPreferencesDto(false, 0, true, 14, IsDefault: false), preferences);
    }

    [Fact]
    public async Task Get_IgnoresPreferencesOfOtherUsers()
    {
        _repository.Preferences.Add(NotificationPreferences.Create(Guid.NewGuid(), false, 0, false, 0, DateTime.UtcNow));

        var preferences = await _service.GetAsync(CancellationToken.None);

        Assert.True(preferences.IsDefault);
    }

    [Fact]
    public async Task Update_FirstTime_CreatesPreferencesForCurrentUser()
    {
        var result = await _service.UpdateAsync(Request(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new NotificationPreferencesDto(true, 1, false, 7, IsDefault: false), result.Value);

        var saved = Assert.Single(_repository.Preferences);
        Assert.Equal(UserId, saved.UserId);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAt.Kind);
        Assert.Equal(saved.CreatedAt, saved.UpdatedAt);
    }

    [Fact]
    public async Task Update_ExistingPreferences_OverwritesValuesAndUpdatedAt()
    {
        await _service.UpdateAsync(Request(), CancellationToken.None);
        _time.Advance(TimeSpan.FromMinutes(5));

        var result = await _service.UpdateAsync(Request(taskEnabled: false, taskDays: 2, eventEnabled: true, eventDays: 0), CancellationToken.None);

        Assert.Equal(new NotificationPreferencesDto(false, 2, true, 0, IsDefault: false), result.Value);

        var saved = Assert.Single(_repository.Preferences);
        Assert.False(saved.TaskRemindersEnabled);
        Assert.True(saved.UpdatedAt > saved.CreatedAt);
        Assert.Equal(1, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_WithoutChanges_DoesNotSaveOrTouchUpdatedAt()
    {
        await _service.UpdateAsync(Request(), CancellationToken.None);
        var updatedAt = _repository.Preferences.Single().UpdatedAt;
        _time.Advance(TimeSpan.FromMinutes(5));

        var result = await _service.UpdateAsync(Request(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(updatedAt, _repository.Preferences.Single().UpdatedAt);
        Assert.Equal(0, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_WhenOtherTabCreatedPreferencesFirst_OverwritesThem()
    {
        // Druga karta zapisała preferencje między odczytem a dodaniem – baza odrzuca drugi wiersz.
        _repository.BeforeAdd = () => _repository.Preferences.Add(NotificationPreferences.Create(UserId, false, 5, true, 5, DateTime.UtcNow));

        var result = await _service.UpdateAsync(Request(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(_repository.Preferences);
        Assert.True(saved.TaskRemindersEnabled);
        Assert.Equal(1, saved.TaskReminderDaysBefore);
        Assert.Equal(7, saved.EventReminderDaysBefore);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(14, 14)]
    public async Task Update_AcceptsBoundaryValues(int taskDays, int eventDays)
    {
        var result = await _service.UpdateAsync(Request(taskDays: taskDays, eventDays: eventDays), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(null, 1, false, 7, "Podaj, czy przypominać o zadaniach.")]
    [InlineData(true, null, false, 7, "Podaj, ile dni wcześniej przypominać o zadaniach.")]
    [InlineData(true, -1, false, 7, "Przypomnienie o zadaniach może być od 0 do 14 dni wcześniej.")]
    [InlineData(true, 15, false, 7, "Przypomnienie o zadaniach może być od 0 do 14 dni wcześniej.")]
    [InlineData(true, 1, null, 7, "Podaj, czy przypominać o wydarzeniach.")]
    [InlineData(true, 1, false, null, "Podaj, ile dni wcześniej przypominać o wydarzeniach.")]
    [InlineData(true, 1, false, -1, "Przypomnienie o wydarzeniach może być od 0 do 14 dni wcześniej.")]
    [InlineData(true, 1, false, 15, "Przypomnienie o wydarzeniach może być od 0 do 14 dni wcześniej.")]
    public async Task Update_RejectsMissingOrOutOfRangeValues(bool? taskEnabled, int? taskDays, bool? eventEnabled, int? eventDays, string message)
    {
        var result = await _service.UpdateAsync(new UpdateNotificationPreferencesRequest(taskEnabled, taskDays, eventEnabled, eventDays), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(NotificationPreferencesErrorType.Validation, result.Error!.Type);
        Assert.Equal(message, result.Error.Message);
        Assert.Empty(_repository.Preferences);
    }

    [Fact]
    public async Task Update_DoesNotChangePreferencesOfOtherUsers()
    {
        var foreign = NotificationPreferences.Create(Guid.NewGuid(), false, 5, false, 5, DateTime.UtcNow);
        _repository.Preferences.Add(foreign);

        await _service.UpdateAsync(Request(), CancellationToken.None);

        Assert.Equal(2, _repository.Preferences.Count);
        Assert.False(foreign.TaskRemindersEnabled);
        Assert.Equal(5, foreign.TaskReminderDaysBefore);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(15, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 15)]
    public void Create_RejectsOutOfRangeDays(int taskDays, int eventDays)
    {
        Assert.Throws<ArgumentException>(() => NotificationPreferences.Create(UserId, true, taskDays, true, eventDays, DateTime.UtcNow));
    }

    [Fact]
    public void Create_RejectsNonUtcDate()
    {
        var local = new DateTime(2027, 1, 10, 8, 0, 0, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => NotificationPreferences.Create(UserId, true, 3, true, 3, local));
    }

    private sealed class TestUser(Guid userId) : ICurrentUser
    {
        public Guid UserId => userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now = _now.Add(by);
    }
}
