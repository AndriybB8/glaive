import { request } from '../../lib/http'

/** Ukończona sesja pracy – trafia do statystyk postępów w nauce. */
export interface PomodoroSessionRecord {
  /** Koniec sesji (ISO, UTC). Przy naturalnym końcu fazy jest taki sam we wszystkich kartach, więc backend zapisze sesję raz. */
  endedAt: string
  /** Czas pracy bez pauz. */
  durationSeconds: number
}

/** POST /api/pomodoro-sessions – 201 dla nowej sesji, 200 gdy ta sama sesja była już zapisana (np. przez drugą kartę). */
export function recordPomodoroSession(record: PomodoroSessionRecord): Promise<unknown> {
  return request<unknown>('/api/pomodoro-sessions', { method: 'POST', body: JSON.stringify(record) })
}
