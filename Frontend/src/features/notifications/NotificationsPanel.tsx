import { useCallback, useEffect, useId, useRef, useState } from 'react'
import { Badge } from '../../components/ui/Badge'
import { IconButton } from '../../components/ui/IconButton'
import { SettingsIcon } from '../../components/ui/icons'
import { ApiError } from '../../lib/http'
import { getNotifications, markAllNotificationsAsRead, markNotificationAsRead } from './api'
import { formatNotificationTime } from './formatNotificationTime'
import type { AppNotification } from './types'

type Filter = 'all' | 'unread'

const typeLabels: Record<AppNotification['type'], string> = {
  upcomingTask: 'Zadanie',
  upcomingEvent: 'Wydarzenie',
}

const LOAD_ERROR = 'Nie udało się wczytać powiadomień.'

interface NotificationsPanelProps {
  id: string
  onClose: () => void
  /** Otwiera ustawienia powiadomień (SCRUM-99) – panel się wtedy zamyka. */
  onOpenSettings: () => void
}

/**
 * Lista powiadomień pod dzwonkiem: wszystkie albo tylko nieprzeczytane, od najnowszych. Nieprzeczytane są wyróżnione
 * (tło i kropka); każde można oznaczyć jako przeczytane, a wszystkie naraz – przyciskiem w nagłówku.
 * Przypięty do okna tuż pod paskiem nawigacji (fixed) – pasek ma overflow-x-auto i przyciąłby panel umieszczony względem dzwonka.
 * Na telefonie zajmuje szerokość ekranu.
 */
export function NotificationsPanel({ id, onClose, onOpenSettings }: NotificationsPanelProps) {
  const headingId = useId()
  const headingRef = useRef<HTMLHeadingElement>(null)
  const [notifications, setNotifications] = useState<AppNotification[] | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [filter, setFilter] = useState<Filter>('all')
  const [markingId, setMarkingId] = useState<string | null>(null)
  const [markingAll, setMarkingAll] = useState(false)
  const [announcement, setAnnouncement] = useState('')

  const load = useCallback(async () => {
    try {
      setNotifications(await getNotifications())
      setLoadError(null)
    } catch {
      setLoadError(LOAD_ERROR)
    }
  }, [])

  useEffect(() => {
    headingRef.current?.focus()
    let ignore = false
    getNotifications()
      .then((result) => {
        if (!ignore) setNotifications(result)
      })
      .catch(() => {
        if (!ignore) setLoadError(LOAD_ERROR)
      })
    return () => {
      ignore = true
    }
  }, [])

  const markLocally = (ids: ReadonlySet<string> | 'all') => {
    const readAt = new Date().toISOString()
    setNotifications(
      (current) => current?.map((n) => (n.readAt === null && (ids === 'all' || ids.has(n.id)) ? { ...n, readAt } : n)) ?? current,
    )
  }

  const handleMarkAsRead = async (notification: AppNotification) => {
    setActionError(null)
    setMarkingId(notification.id)
    try {
      await markNotificationAsRead(notification.id)
      markLocally(new Set([notification.id]))
      setAnnouncement('Oznaczono powiadomienie jako przeczytane.')
    } catch (error) {
      // 404: powiadomienia już nie ma – pobieramy listę od nowa.
      if (error instanceof ApiError && error.status === 404) void load()
      else setActionError('Nie udało się oznaczyć powiadomienia jako przeczytanego.')
    } finally {
      setMarkingId(null)
    }
  }

  const handleMarkAll = async () => {
    setActionError(null)
    setMarkingAll(true)
    try {
      await markAllNotificationsAsRead()
      markLocally('all')
      setAnnouncement('Oznaczono wszystkie powiadomienia jako przeczytane.')
    } catch {
      setActionError('Nie udało się oznaczyć powiadomień jako przeczytanych.')
    } finally {
      setMarkingAll(false)
    }
  }

  const unreadCount = notifications?.filter((n) => n.readAt === null).length ?? 0
  const visible = notifications?.filter((n) => filter === 'all' || n.readAt === null) ?? []

  return (
    <section
      id={id}
      role="dialog"
      aria-labelledby={headingId}
      className="fixed inset-x-2 top-[3.25rem] z-50 flex max-h-[75dvh] flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl sm:inset-x-auto sm:right-3 sm:w-96"
    >
      <header className="flex items-center justify-between gap-2 border-b border-slate-100 px-4 pt-3 pb-2">
        <h2 id={headingId} ref={headingRef} tabIndex={-1} className="text-base font-semibold text-slate-900 outline-none">
          Powiadomienia
        </h2>
        <div className="flex items-center gap-1">
          <button
            type="button"
            onClick={() => void handleMarkAll()}
            disabled={unreadCount === 0 || markingAll}
            aria-label="Oznacz wszystkie powiadomienia jako przeczytane"
            className="rounded-md px-2 py-1 text-sm font-medium text-blue-700 hover:bg-blue-50 focus-visible:outline-2 focus-visible:outline-blue-600 disabled:text-slate-400 disabled:hover:bg-transparent"
          >
            {markingAll ? 'Zapisywanie…' : 'Oznacz wszystkie'}
          </button>
          <IconButton label="Ustawienia powiadomień" onClick={onOpenSettings}>
            <SettingsIcon />
          </IconButton>
        </div>
      </header>

      <div role="radiogroup" aria-label="Pokaż" className="flex gap-1 border-b border-slate-100 px-3 py-2">
        {(
          [
            ['all', 'Wszystkie'],
            ['unread', `Nieprzeczytane${unreadCount > 0 ? ` (${unreadCount})` : ''}`],
          ] as const
        ).map(([value, label]) => (
          <button
            key={value}
            type="button"
            role="radio"
            aria-checked={filter === value}
            onClick={() => setFilter(value)}
            className={`rounded-full px-3 py-1 text-sm ${
              filter === value ? 'bg-slate-900 font-medium text-white' : 'text-slate-600 hover:bg-slate-100'
            }`}
          >
            {label}
          </button>
        ))}
      </div>

      <p role="status" className="sr-only">
        {announcement}
      </p>
      {actionError && (
        <p role="alert" className="border-b border-red-100 bg-red-50 px-4 py-2 text-sm text-red-800">
          {actionError}
        </p>
      )}

      <div className="min-h-0 flex-1 overflow-y-auto">
        {loadError && !notifications ? (
          <div className="p-4 text-sm text-slate-600">
            <p>{loadError}</p>
            <button type="button" onClick={() => void load()} className="mt-2 font-medium text-blue-700 hover:underline">
              Spróbuj ponownie
            </button>
          </div>
        ) : !notifications ? (
          <p role="status" className="p-4 text-sm text-slate-500">
            Wczytywanie…
          </p>
        ) : visible.length === 0 ? (
          <p className="p-4 text-sm text-slate-500">
            {filter === 'unread'
              ? 'Wszystko przeczytane.'
              : 'Brak powiadomień. Przypomnienia o zbliżających się terminach zadań i wydarzeń pojawią się tutaj.'}
          </p>
        ) : (
          <ul className="divide-y divide-slate-100">
            {visible.map((notification) => {
              const unread = notification.readAt === null
              return (
                <li key={notification.id} className={`flex items-start gap-3 px-4 py-3 text-sm ${unread ? 'bg-blue-50/60' : ''}`}>
                  <span aria-hidden className={`mt-1.5 size-2 shrink-0 rounded-full ${unread ? 'bg-blue-600' : 'bg-transparent'}`} />
                  <div className="min-w-0 flex-1">
                    <p className={`break-words ${unread ? 'font-medium text-slate-900' : 'text-slate-600'}`}>
                      {unread && <span className="sr-only">Nieprzeczytane: </span>}
                      {notification.message}
                    </p>
                    <div className="mt-1 flex flex-wrap items-center gap-x-2 gap-y-1">
                      {notification.isImportant && <Badge tone="blue">Ważne</Badge>}
                      <Badge tone="neutral">{typeLabels[notification.type]}</Badge>
                      <time
                        dateTime={notification.createdAt}
                        title={new Date(notification.createdAt).toLocaleString('pl-PL')}
                        className="text-xs text-slate-500"
                      >
                        {formatNotificationTime(notification.createdAt)}
                      </time>
                    </div>
                  </div>
                  {unread && (
                    <button
                      type="button"
                      onClick={() => void handleMarkAsRead(notification)}
                      disabled={markingId === notification.id}
                      aria-label={`Oznacz jako przeczytane: ${notification.message}`}
                      title="Oznacz jako przeczytane"
                      className="shrink-0 rounded-md px-2 py-1 text-xs font-medium text-slate-600 hover:bg-white hover:text-slate-900 focus-visible:outline-2 focus-visible:outline-blue-600 disabled:opacity-60"
                    >
                      {markingId === notification.id ? '…' : 'Przeczytane'}
                    </button>
                  )}
                </li>
              )
            })}
          </ul>
        )}
      </div>

      <footer className="border-t border-slate-100 px-4 py-2 text-right">
        <button type="button" onClick={onClose} className="text-sm text-slate-600 hover:text-slate-900">
          Zamknij
        </button>
      </footer>
    </section>
  )
}
