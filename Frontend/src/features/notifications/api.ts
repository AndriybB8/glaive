import { request } from '../../lib/http'
import type { AppNotification } from './types'

/** Ważne powiadomienia (GET /api/notifications/important, SCRUM-117), od najnowszych – także już przeczytane. Limit 1–50. */
export function getImportantNotifications(limit: number): Promise<AppNotification[]> {
  return request<AppNotification[]>(`/api/notifications/important?limit=${limit}`)
}

/** Liczba wszystkich nieprzeczytanych powiadomień (nie tylko ważnych). */
export function getUnreadCount(): Promise<number> {
  return request<number>('/api/notifications/unread-count')
}

/** Oznacza powiadomienie jako przeczytane. Ponowne wywołanie nic nie zmienia; cudze albo usunięte – 404. */
export function markNotificationAsRead(id: string): Promise<void> {
  return request<void>(`/api/notifications/${id}/read`, { method: 'POST' })
}
