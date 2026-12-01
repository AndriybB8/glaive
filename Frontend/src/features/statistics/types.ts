/** Jeden dzień okresu – także bez aktywności (same zera). */
export interface StatisticsDay {
  /** "yyyy-MM-dd" */
  date: string
  completedTasks: number
  /** Czas pracy w sesjach Pomodoro, bez pauz. */
  focusSeconds: number
  pomodoroSessions: number
}

/** Podsumowanie postępów (StatisticsSummaryDto): sumy za okres i każdy dzień po kolei. */
export interface StatisticsSummary {
  from: string
  to: string
  timeZone: string
  completedTasks: number
  focusSeconds: number
  pomodoroSessions: number
  days: StatisticsDay[]
}
