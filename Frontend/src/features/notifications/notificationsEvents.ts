/**
 * Sygnał w obrębie karty: „stan powiadomień się zmienił” (np. oznaczono jako przeczytane).
 * Dzwonek w pasku nawigacji i widżet na pulpicie pobierają wtedy dane od nowa, więc zawsze się zgadzają.
 */
const EVENT = 'sp:notifications-changed'

export function notifyNotificationsChanged(): void {
  window.dispatchEvent(new Event(EVENT))
}

/** Nasłuch zmian; zwraca funkcję, która go wyłącza (do sprzątania w useEffect). */
export function onNotificationsChanged(listener: () => void): () => void {
  window.addEventListener(EVENT, listener)
  return () => window.removeEventListener(EVENT, listener)
}
