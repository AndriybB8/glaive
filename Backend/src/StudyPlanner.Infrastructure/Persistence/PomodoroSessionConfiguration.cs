using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPlanner.Domain.Pomodoro;
using StudyPlanner.Domain.Users;

namespace StudyPlanner.Infrastructure.Persistence;

/// <summary>
/// Tabela pomodoro_sessions – ukończone sesje pracy w timerze Pomodoro (do statystyk).
/// Usunięcie użytkownika usuwa jego sesje (kaskada).
/// </summary>
internal sealed class PomodoroSessionConfiguration : IEntityTypeConfiguration<PomodoroSession>
{
    public void Configure(EntityTypeBuilder<PomodoroSession> builder)
    {
        builder.ToTable("pomodoro_sessions", table =>
            table.HasCheckConstraint(
                "ck_pomodoro_sessions_duration_seconds",
                $"duration_seconds BETWEEN {PomodoroSession.MinDurationSeconds} AND {PomodoroSession.MaxDurationSeconds}"));

        builder.HasKey(s => s.Id).HasName("pk_pomodoro_sessions");
        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(s => s.UserId).HasColumnName("user_id");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .HasConstraintName("fk_pomodoro_sessions_users_user_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(s => s.EndedAt).HasColumnName("ended_at");
        builder.Property(s => s.DurationSeconds).HasColumnName("duration_seconds");
        builder.Property(s => s.CreatedAt).HasColumnName("created_at");

        // Ta sama sesja wysłana z kilku kart zapisuje się raz. Indeks zaczyna się od user_id,
        // więc służy też kluczowi obcemu i statystykom „sesje użytkownika w zakresie dat”.
        builder.HasIndex(s => new { s.UserId, s.EndedAt })
            .IsUnique()
            .HasDatabaseName("ux_pomodoro_sessions_user_id_ended_at");
    }
}
