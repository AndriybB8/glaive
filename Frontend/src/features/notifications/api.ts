import { request } from '../../lib/http'
import { notifyNotificationsChanged } from './notificationsEvents'
import type { AppNotification } from './types'

/** Ważne powiadomienia (GET /api/notifications/important, SCRUM-117), od najnowszych – także już przeczytane. Limit 1–50. */
/** Wszystkie powiadomienia użytkownika (GET /api/notifications), od najnowszych – przeczytane i nieprzeczytane. */
export function getNotifications(): Promise<AppNotification[]> {
  return request<AppNotification[]>('/api/notifications')
}

export function getImportantNotifications(limit: number): Promise<AppNotification[]> {
  return request<AppNotification[]>(`/api/notifications/important?limit=${limit}`)
}

/** Liczba wszystkich nieprzeczytanych powiadomień (nie tylko ważnych). */
export function getUnreadCount(): Promise<number> {
  return request<number>('/api/notifications/unread-count')
}

/** Oznacza powiadomienie jako przeczytane. Ponowne wywołanie nic nie zmienia; cudze albo usunięte – 404. */
export async function markNotificationAsRead(id: string): Promise<void> {
  await request<void>(`/api/notifications/${id}/read`, { method: 'POST' })
  notifyNotificationsChanged()
}

/** Oznacza wszystkie powiadomienia jako przeczytane. */
export async function markAllNotificationsAsRead(): Promise<void> {
  await request<void>('/api/notifications/read-all', { method: 'POST' })
  notifyNotificationsChanged()
}
