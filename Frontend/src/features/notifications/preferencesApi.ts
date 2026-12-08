import { request } from '../../lib/http'

/** Najmniej i najwięcej dni wcześniej – te same granice sprawdza backend (NotificationPreferences). 0 = w dniu terminu. */
export const MIN_DAYS_BEFORE = 0
export const MAX_DAYS_BEFORE = 14

/** O czym przypominać i ile dni przed terminem (NotificationPreferencesDto, SCRUM-100). */
export interface NotificationPreferences {
  taskRemindersEnabled: boolean
  taskReminderDaysBefore: number
  eventRemindersEnabled: boolean
  eventReminderDaysBefore: number
}

export interface NotificationPreferencesResponse extends NotificationPreferences {
  /** Użytkownik niczego jeszcze nie zapisał – to wartości domyślne. */
  isDefault: boolean
}

/** Wartości domyślne backendu: zadania i wydarzenia, 3 dni wcześniej. */
export const DEFAULT_NOTIFICATION_PREFERENCES: NotificationPreferences = {
  taskRemindersEnabled: true,
  taskReminderDaysBefore: 3,
  eventRemindersEnabled: true,
  eventReminderDaysBefore: 3,
}

/** Zapisane preferencje albo domyślne (z `isDefault: true`). */
export function getNotificationPreferences(): Promise<NotificationPreferencesResponse> {
  return request<NotificationPreferencesResponse>('/api/notification-preferences')
}

/** Zapisuje pełny zestaw preferencji. Błąd walidacji – 400 z komunikatem po polsku. */
export function saveNotificationPreferences(preferences: NotificationPreferences): Promise<NotificationPreferencesResponse> {
  return request<NotificationPreferencesResponse>('/api/notification-preferences', {
    method: 'PUT',
    body: JSON.stringify(preferences),
  })
}
