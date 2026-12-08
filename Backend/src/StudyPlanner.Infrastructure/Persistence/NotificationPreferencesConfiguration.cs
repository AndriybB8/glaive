using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Notifications;
using StudyPlanner.Domain.Users;

namespace StudyPlanner.Infrastructure.Persistence;

/// <summary>
/// Tabela notification_preferences – o czym i ile dni wcześniej przypominać. Jeden wiersz na użytkownika,
/// więc kluczem głównym jest user_id. Wiersz powstaje dopiero przy pierwszym zapisie – wcześniej API zwraca
/// wartości domyślne, a generator przypomnień też ich używa.
/// </summary>
internal sealed class NotificationPreferencesConfiguration : IEntityTypeConfiguration<NotificationPreferences>
{
    public void Configure(EntityTypeBuilder<NotificationPreferences> builder)
    {
        builder.ToTable("notification_preferences", table =>
        {
            // Te same zakresy, które sprawdza encja – zabezpieczenie przed zapisem z pominięciem aplikacji.
            table.HasCheckConstraint(
                "ck_notification_preferences_task_reminder_days_before",
                $"task_reminder_days_before BETWEEN {NotificationPreferences.MinDaysBefore} AND {NotificationPreferences.MaxDaysBefore}");
            table.HasCheckConstraint(
                "ck_notification_preferences_event_reminder_days_before",
                $"event_reminder_days_before BETWEEN {NotificationPreferences.MinDaysBefore} AND {NotificationPreferences.MaxDaysBefore}");
        });

        builder.HasKey(p => p.UserId).HasName("pk_notification_preferences");

        // Usunięcie użytkownika usuwa jego preferencje.
        builder.Property(p => p.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<NotificationPreferences>(p => p.UserId)
            .HasConstraintName("fk_notification_preferences_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.TaskRemindersEnabled).HasColumnName("task_reminders_enabled");
        builder.Property(p => p.TaskReminderDaysBefore).HasColumnName("task_reminder_days_before");
        builder.Property(p => p.EventRemindersEnabled).HasColumnName("event_reminders_enabled");
        builder.Property(p => p.EventReminderDaysBefore).HasColumnName("event_reminder_days_before");

        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");
    }
}
