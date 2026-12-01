using StudyPlanner.Domain.Tasks;

namespace StudyPlanner.UnitTests.Tasks;

public class TaskItemTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ScheduleId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private static TaskItem Create(TaskItemStatus status = TaskItemStatus.ToDo) =>
        TaskItem.Create(UserId, ScheduleId, "Powtórka", null, null, TaskPriority.Medium, status, Now);

    private static void Update(TaskItem task, TaskItemStatus status, DateTime utcNow) =>
        task.Update(task.Title, task.Description, task.DueDate, task.Priority, status, utcNow);

    [Theory]
    [InlineData(TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.InProgress)]
    public void Create_NotDone_HasNoCompletionDate(TaskItemStatus status)
    {
        var task = Create(status);

        Assert.Equal(status, task.Status);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void Create_Done_IsCompletedNow()
    {
        var task = Create(TaskItemStatus.Done);

        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Equal(Now, task.CompletedAt);
    }

    [Fact]
    public void ChangeStatus_ToDone_SetsCompletionDate()
    {
        var task = Create();
        var later = Now.AddHours(2);

        task.ChangeStatus(TaskItemStatus.Done, later);

        Assert.Equal(later, task.CompletedAt);
    }

    [Fact]
    public void ChangeStatus_DoneAgain_KeepsFirstCompletionDate()
    {
        var task = Create();
        var completed = Now.AddHours(1);
        task.ChangeStatus(TaskItemStatus.Done, completed);

        task.ChangeStatus(TaskItemStatus.Done, completed.AddHours(1));

        Assert.Equal(completed, task.CompletedAt);
    }

    [Theory]
    [InlineData(TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.InProgress)]
    public void ChangeStatus_FromDoneBack_ClearsCompletionDate(TaskItemStatus status)
    {
        var task = Create(TaskItemStatus.Done);

        task.ChangeStatus(status, Now.AddHours(1));

        Assert.Equal(status, task.Status);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void ChangeStatus_CompletedAgainAfterUndo_UsesNewDate()
    {
        var task = Create(TaskItemStatus.Done);
        task.ChangeStatus(TaskItemStatus.InProgress, Now.AddHours(1));
        var again = Now.AddDays(1);

        task.ChangeStatus(TaskItemStatus.Done, again);

        Assert.Equal(again, task.CompletedAt);
    }

    [Fact]
    public void Update_FollowsTheSameRules()
    {
        var task = Create();
        var completed = Now.AddHours(1);

        Update(task, TaskItemStatus.Done, completed);
        Assert.Equal(completed, task.CompletedAt);

        // Edycja tytułu ukończonego zadania nie zmienia daty ukończenia.
        task.Update("Powtórka – rozdział 2", null, null, TaskPriority.High, TaskItemStatus.Done, completed.AddHours(1));
        Assert.Equal(completed, task.CompletedAt);

        Update(task, TaskItemStatus.ToDo, completed.AddHours(2));
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void ChangeStatus_UnknownStatus_LeavesCompletionUnchanged()
    {
        var task = Create(TaskItemStatus.Done);

        Assert.Throws<ArgumentOutOfRangeException>(() => task.ChangeStatus((TaskItemStatus)99, Now.AddHours(1)));

        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Equal(Now, task.CompletedAt);
    }
}
