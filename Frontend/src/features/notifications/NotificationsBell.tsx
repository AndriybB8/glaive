import { useCallback, useEffect, useId, useRef, useState } from 'react'
import { BellIcon } from '../../components/ui/icons'
import { getUnreadCount } from './api'
import { onNotificationsChanged } from './notificationsEvents'
import { NotificationSettingsDialog } from './NotificationSettingsDialog'
import { NotificationsPanel } from './NotificationsPanel'

/** Przypomnienia powstają w tle (co godzinę) i backend nie wysyła ich na żywo – licznik sprawdzamy co minutę. */
const REFRESH_MS = 60_000

/**
 * Dzwonek w pasku nawigacji z licznikiem nieprzeczytanych (SCRUM-97). Widoczny na każdej zakładce;
 * po kliknięciu otwiera panel z listą powiadomień. Z panelu otwiera się okno ustawień powiadomień (SCRUM-99).
 */
export function NotificationsBell() {
  const [unread, setUnread] = useState<number | null>(null)
  const [open, setOpen] = useState(false)
  const [settingsOpen, setSettingsOpen] = useState(false)
  /** Przycisk ustawień był w zamkniętym już panelu – po zamknięciu okna ustawień fokus wraca na dzwonek. */
  const returnFocusRef = useRef(false)
  const panelId = useId()
  const buttonRef = useRef<HTMLButtonElement>(null)
  const wrapperRef = useRef<HTMLDivElement>(null)

  const refresh = useCallback(() => {
    getUnreadCount()
      .then(setUnread)
      .catch(() => undefined) // Bez licznika dzwonek dalej działa – lista pokaże błąd sama.
  }, [])

  useEffect(() => {
    refresh()
    const refreshIfVisible = () => {
      if (document.visibilityState === 'visible') refresh()
    }
    const interval = window.setInterval(refreshIfVisible, REFRESH_MS)
    document.addEventListener('visibilitychange', refreshIfVisible)
    const stopListening = onNotificationsChanged(refresh)
    return () => {
      window.clearInterval(interval)
      document.removeEventListener('visibilitychange', refreshIfVisible)
      stopListening()
    }
  }, [refresh])

  useEffect(() => {
    // Efekt rodzica biegnie po sprzątaniu okna (dialog.close()), więc strona nie jest już zablokowana przez modal.
    if (!settingsOpen && returnFocusRef.current) {
      returnFocusRef.current = false
      buttonRef.current?.focus()
    }
  }, [settingsOpen])

  const close = useCallback((returnFocus: boolean) => {
    setOpen(false)
    if (returnFocus) buttonRef.current?.focus()
  }, [])

  // Zamknięcie kliknięciem poza panelem albo klawiszem Escape.
  useEffect(() => {
    if (!open) return
    const handlePointer = (event: PointerEvent) => {
      if (!wrapperRef.current?.contains(event.target as Node)) close(false)
    }
    const handleKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') close(true)
    }
    document.addEventListener('pointerdown', handlePointer)
    document.addEventListener('keydown', handleKey)
    return () => {
      document.removeEventListener('pointerdown', handlePointer)
      document.removeEventListener('keydown', handleKey)
    }
  }, [open, close])

  const count = unread ?? 0
  const label = count > 0 ? `Powiadomienia, nieprzeczytane: ${count}` : 'Powiadomienia'

  return (
    <div ref={wrapperRef} className="relative">
      <button
        ref={buttonRef}
        type="button"
        onClick={() => setOpen((current) => !current)}
        aria-label={label}
        aria-expanded={open}
        aria-controls={open ? panelId : undefined}
        title="Powiadomienia"
        className="relative flex size-10 items-center justify-center rounded-full text-slate-600 hover:bg-slate-100 hover:text-slate-900 focus-visible:outline-2 focus-visible:outline-blue-600 sm:size-9"
      >
        <BellIcon />
        {count > 0 && (
          <span
            aria-hidden
            className="absolute top-1 right-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-red-600 px-1 text-[10px] leading-none font-semibold text-white tabular-nums"
          >
            {count > 99 ? '99+' : count}
          </span>
        )}
      </button>

      {open && (
        <NotificationsPanel
          id={panelId}
          onClose={() => close(true)}
          onOpenSettings={() => {
            close(false)
            setSettingsOpen(true)
          }}
        />
      )}
      {settingsOpen && (
        <NotificationSettingsDialog
          onClose={() => {
            setSettingsOpen(false)
            returnFocusRef.current = true
          }}
        />
      )}
    </div>
  )
}
