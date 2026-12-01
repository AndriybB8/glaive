import { useCallback, useEffect, useState } from 'react'
import { Alert } from '../../components/ui/Alert'
import { Badge } from '../../components/ui/Badge'
import { Button } from '../../components/ui/Button'
import { ApiError } from '../../lib/http'
import { getImportantNotifications, getUnreadCount, markNotificationAsRead } from '../notifications/api'
import { formatNotificationTime } from '../notifications/formatNotificationTime'
import { onNotificationsChanged } from '../notifications/notificationsEvents'
import type { AppNotification } from '../notifications/types'

/** Ile ważnych powiadomień pobieramy – backend zwraca też przeczytane, więc bierzemy z zapasem. */
const FETCH_LIMIT = 20
/** Ile nieprzeczytanych pokazuje widżet. */
const VISIBLE_LIMIT = 5
/** Przypomnienia powstają w tle, więc widżet co minutę sprawdza nowe (tylko gdy karta jest widoczna). */
const REFRESH_MS = 60_000

const LOAD_ERROR = 'Nie udało się wczytać powiadomień. Sprawdź, czy backend jest uruchomiony.'

const typeLabels: Record<AppNotification['type'], string> = {
  upcomingTask: 'Zadanie',
  upcomingEvent: 'Wydarzenie',
}

interface WidgetData {
  /** Nieprzeczytane ważne powiadomienia, od najnowszych. */
  unread: AppNotification[]
  /** Wszystkie nieprzeczytane (także nieważne); `null`, gdy licznik się nie wczytał. */
  unreadTotal: number | null
}

async function loadWidget(): Promise<WidgetData> {
  const [important, total] = await Promise.allSettled([getImportantNotifications(FETCH_LIMIT), getUnreadCount()])
  if (important.status === 'rejected') throw important.reason
  return {
    unread: important.value.filter((n) => n.readAt === null),
    unreadTotal: total.status === 'fulfilled' ? total.value : null,
  }
}

/**
 * Widżet „Ważne powiadomienia” (SCRUM-116, historyjka SCRUM-88): ostatnie nieprzeczytane ważne przypomnienia –
 * zadania o wysokim priorytecie albo po terminie. Każde można oznaczyć jako przeczytane; wtedy znika z widżetu.
 * Odświeża się po powrocie do karty i co minutę, gdy karta jest widoczna.
 */
export function ImportantNotificationsWidget() {
  const [data, setData] = useState<WidgetData | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [markingId, setMarkingId] = useState<string | null>(null)
  const [announcement, setAnnouncement] = useState('')

  const reload = useCallback(async () => {
    try {
      setData(await loadWidget())
      setLoadError(null)
    } catch {
      setLoadError(LOAD_ERROR)
    }
  }, [])

  useEffect(() => {
    let ignore = false
    loadWidget()
      .then((next) => {
        if (!ignore) setData(next)
      })
      .catch(() => {
        if (!ignore) setLoadError(LOAD_ERROR)
      })

    const refreshIfVisible = () => {
      if (document.visibilityState === 'visible') void reload()
    }
    const interval = window.setInterval(refreshIfVisible, REFRESH_MS)
    document.addEventListener('visibilitychange', refreshIfVisible)
    // Przeczytane w panelu powiadomień (dzwonek w pasku) – widżet od razu się zgadza.
    const stopListening = onNotificationsChanged(() => void reload())
    return () => {
      ignore = true
      window.clearInterval(interval)
      document.removeEventListener('visibilitychange', refreshIfVisible)
      stopListening()
    }
  }, [reload])

  const removeNotification = (id: string) =>
    setData(
      (current) =>
        current && {
          unread: current.unread.filter((n) => n.id !== id),
          unreadTotal: current.unreadTotal === null ? null : Math.max(0, current.unreadTotal - 1),
        },
    )

  const handleMarkAsRead = async (notification: AppNotification) => {
    setActionError(null)
    setMarkingId(notification.id)
    try {
      await markNotificationAsRead(notification.id)
      removeNotification(notification.id)
      setAnnouncement('Oznaczono powiadomienie jako przeczytane.')
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) {
        // Powiadomienia już nie ma (np. konto usunięte w innej karcie) – i tak nie ma czego pokazywać.
        removeNotification(notification.id)
      } else {
        setActionError('Nie udało się oznaczyć powiadomienia jako przeczytanego. Spróbuj ponownie.')
      }
    } finally {
      setMarkingId(null)
    }
  }

  const visible = data?.unread.slice(0, VISIBLE_LIMIT) ?? []
  const hiddenCount = data ? data.unread.length - visible.length : 0

  return (
    <section aria-labelledby="important-notifications-title" className="mt-8">
      <div className="mb-3 flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
        <h2 id="important-notifications-title" className="flex items-center gap-2 text-lg font-semibold text-slate-900">
          Ważne powiadomienia
          {data && data.unread.length > 0 && (
            <Badge tone="blue">
              {data.unread.length >= FETCH_LIMIT ? `${FETCH_LIMIT}+` : data.unread.length}
              <span className="sr-only"> nieprzeczytanych</span>
            </Badge>
          )}
        </h2>
        {data?.unreadTotal != null && (
          <p className="text-sm text-slate-500">
            Wszystkich nieprzeczytanych: <span className="font-medium text-slate-700 tabular-nums">{data.unreadTotal}</span>
          </p>
        )}
      </div>

      <p role="status" className="sr-only">
        {announcement}
      </p>
      {actionError && (
        <div className="mb-3">
          <Alert tone="error">{actionError}</Alert>
        </div>
      )}

      {loadError && !data ? (
        <div className="rounded-xl border border-slate-200 p-4 text-sm text-slate-600">
          <p>{loadError}</p>
          <button type="button" onClick={() => void reload()} className="mt-2 font-medium text-blue-700 hover:underline">
            Spróbuj ponownie
          </button>
        </div>
      ) : !data ? (
        <p role="status" className="text-sm text-slate-500">
          Wczytywanie…
        </p>
      ) : visible.length === 0 ? (
        <div className="rounded-xl border border-slate-200 p-4 text-sm text-slate-500">
          Brak nowych ważnych powiadomień. Pojawią się tu zadania o wysokim priorytecie i te po terminie.
        </div>
      ) : (
        <div className="rounded-xl border border-slate-200 bg-white">
          <ul className="divide-y divide-slate-100">
            {visible.map((notification) => (
              <NotificationRow
                key={notification.id}
                notification={notification}
                busy={markingId === notification.id}
                onMarkAsRead={() => void handleMarkAsRead(notification)}
              />
            ))}
          </ul>
          {hiddenCount > 0 && (
            <p className="border-t border-slate-100 px-4 py-2 text-xs text-slate-500">
              Starszych nieprzeczytanych: {hiddenCount}. Pojawią się tu, gdy oznaczysz powyższe jako przeczytane.
            </p>
          )}
        </div>
      )}
    </section>
  )
}

interface NotificationRowProps {
  notification: AppNotification
  busy: boolean
  onMarkAsRead: () => void
}

function NotificationRow({ notification, busy, onMarkAsRead }: NotificationRowProps) {
  return (
    <li className="flex items-start gap-3 px-4 py-3 text-sm">
      <span aria-hidden="true" className="mt-1.5 size-2 shrink-0 rounded-full bg-blue-600" />
      <div className="min-w-0 flex-1">
        <p className="break-words text-slate-900">{notification.message}</p>
        <div className="mt-1 flex flex-wrap items-center gap-x-2 gap-y-1">
          <Badge tone="neutral">{typeLabels[notification.type]}</Badge>
          <time dateTime={notification.createdAt} title={new Date(notification.createdAt).toLocaleString('pl-PL')} className="text-xs text-slate-500">
            {formatNotificationTime(notification.createdAt)}
          </time>
        </div>
      </div>
      <Button variant="ghost" disabled={busy} onClick={onMarkAsRead} className="shrink-0" aria-label={`Oznacz jako przeczytane: ${notification.message}`}>
        {busy ? 'Zapisywanie…' : 'Przeczytane'}
      </Button>
    </li>
  )
}
