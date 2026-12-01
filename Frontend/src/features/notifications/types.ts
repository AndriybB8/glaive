/** Rodzaj przypomnienia – backend tworzy je w tle (ReminderBackgroundService) dla zbliżających się terminów. */
export type NotificationType = 'upcomingTask' | 'upcomingEvent'

/** Powiadomienie użytkownika (NotificationDto). Daty w UTC (ISO 8601). */
export interface AppNotification {
  id: string
  type: NotificationType
  message: string
  /** Zadanie o wysokim priorytecie albo po terminie. */
  isImportant: boolean
  createdAt: string
  /** `null` – nieprzeczytane. */
  readAt: string | null
}
