import { request } from '../../lib/http'
import type { StatisticsSummary } from './types'

/**
 * Podsumowanie postępów za dni `from`–`to` włącznie (GET /api/statistics/summary, SCRUM-111). Dni liczone w strefie
 * `timeZone` (IANA, np. Europe/Warsaw); okres najwyżej 366 dni.
 */
export function getStatisticsSummary(from: string, to: string, timeZone: string): Promise<StatisticsSummary> {
  const query = new URLSearchParams({ from, to, timeZone })
  return request<StatisticsSummary>(`/api/statistics/summary?${query.toString()}`)
}

/** Strefa czasowa przeglądarki – wyznacza, do którego dnia należy ukończone zadanie albo sesja. */
export function browserTimeZone(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone
}
