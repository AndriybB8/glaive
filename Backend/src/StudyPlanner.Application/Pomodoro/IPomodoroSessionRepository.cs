using StudyPlanner.Domain.Pomodoro;

namespace StudyPlanner.Application.Pomodoro;

public interface IPomodoroSessionRepository
{
    /// <summary>
    /// Zapisuje sesję. Zwraca false, gdy użytkownik ma już sesję zakończoną w tej samej chwili
    /// (ta sama sesja wysłana z kilku kart) – wtedy nic się nie zmienia.
    /// </summary>
    Task<bool> AddAsync(PomodoroSession session, CancellationToken cancellationToken);

    /// <summary>Sesja użytkownika zakończona dokładnie w <paramref name="endedAt"/>, jeśli jest.</summary>
    Task<PomodoroSession?> GetByEndAsync(Guid userId, DateTime endedAt, CancellationToken cancellationToken);
}
