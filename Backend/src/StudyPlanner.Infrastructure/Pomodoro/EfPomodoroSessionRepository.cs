using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyPlanner.Application.Pomodoro;
using StudyPlanner.Domain.Pomodoro;
using StudyPlanner.Infrastructure.Persistence;

namespace StudyPlanner.Infrastructure.Pomodoro;

public sealed class EfPomodoroSessionRepository(AppDbContext db) : IPomodoroSessionRepository
{
    public async Task<bool> AddAsync(PomodoroSession session, CancellationToken cancellationToken)
    {
        db.PomodoroSessions.Add(session);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Ta sama sesja z innej karty (ux_pomodoro_sessions_user_id_ended_at). Nieudany wiersz nie może zostać w kontekście.
            db.Entry(session).State = EntityState.Detached;
            return false;
        }
    }

    public Task<PomodoroSession?> GetByEndAsync(Guid userId, DateTime endedAt, CancellationToken cancellationToken) =>
        db.PomodoroSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId && s.EndedAt == endedAt, cancellationToken);
}
