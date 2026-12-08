using Microsoft.EntityFrameworkCore;
using StudyPlanner.Domain.Calendar;
using StudyPlanner.Domain.Files;
using StudyPlanner.Domain.Flashcards;
using StudyPlanner.Domain.NoteGroups;
using StudyPlanner.Domain.Notes;
using StudyPlanner.Domain.NoteTasks;
using StudyPlanner.Domain.Notifications;
using StudyPlanner.Domain.Pomodoro;
using StudyPlanner.Domain.Schedules;
using StudyPlanner.Domain.Tags;
using StudyPlanner.Domain.Tasks;
using StudyPlanner.Domain.TaskTags;
using StudyPlanner.Domain.TodoLists;
using StudyPlanner.Domain.Users;

namespace StudyPlanner.Infrastructure.Persistence;

/// <summary>
/// Kontekst bazy PostgreSQL. Mapowanie tabel jest w klasach *Configuration w tym folderze.
/// Kolejne tabele (users…) dodajemy jako DbSet + konfiguracja + migracja.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Note> Notes => Set<Note>();

    public DbSet<NoteGroup> NoteGroups => Set<NoteGroup>();

    /// <summary>Powiązania notatek z zadaniami (tabela note_tasks).</summary>
    public DbSet<NoteTaskLink> NoteTaskLinks => Set<NoteTaskLink>();

    public DbSet<Schedule> Schedules => Set<Schedule>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<TodoList> TodoLists => Set<TodoList>();

    public DbSet<TodoItem> TodoItems => Set<TodoItem>();

    /// <summary>Osoby, którym udostępniono listy (tabela todo_list_members).</summary>
    public DbSet<TodoListMember> TodoListMembers => Set<TodoListMember>();

    public DbSet<TaskTag> TaskTags => Set<TaskTag>();

    /// <summary>Ustawienia timera Pomodoro – jeden wiersz na użytkownika.</summary>
    public DbSet<PomodoroSettings> PomodoroSettings => Set<PomodoroSettings>();

    /// <summary>Ukończone sesje pracy w timerze Pomodoro – do statystyk (tabela pomodoro_sessions).</summary>
    public DbSet<PomodoroSession> PomodoroSessions => Set<PomodoroSession>();

    public DbSet<ScheduleMember> ScheduleMembers => Set<ScheduleMember>();

    public DbSet<UploadedFile> Files => Set<UploadedFile>();

    /// <summary>Własne wydarzenia kalendarza: jednorazowe, serie i wyjątki serii (tabela calendar_events).</summary>
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();

    /// <summary>Preferencje powiadomień – jeden wiersz na użytkownika (tabela notification_preferences).</summary>
    public DbSet<NotificationPreferences> NotificationPreferences => Set<NotificationPreferences>();

    public DbSet<FlashcardDeck> FlashcardDecks => Set<FlashcardDeck>();
    public DbSet<Flashcard> Flashcards => Set<Flashcard>();

    /// <summary>Stan powtórek fiszek (SM-2) i termin następnej powtórki – jeden wiersz na fiszkę.</summary>
    public DbSet<FlashcardReviewState> FlashcardReviewStates => Set<FlashcardReviewState>();

    /// <summary>Historia odpowiedzi w trybie nauki (tabela flashcard_reviews).</summary>
    public DbSet<FlashcardReview> FlashcardReviews => Set<FlashcardReview>();

    public DbSet<FlashcardGenerationAttempt> FlashcardGenerationAttempts => Set<FlashcardGenerationAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
