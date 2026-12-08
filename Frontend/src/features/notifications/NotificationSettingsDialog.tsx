import { useEffect, useId, useRef, useState, type Ref, type SubmitEvent } from 'react'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Dialog } from '../../components/ui/Dialog'
import { SelectField } from '../../components/ui/SelectField'
import { ApiError } from '../../lib/http'
import { addDays, fromIsoDate, todayIso } from '../calendar/dates'
import {
  DEFAULT_NOTIFICATION_PREFERENCES,
  MAX_DAYS_BEFORE,
  MIN_DAYS_BEFORE,
  getNotificationPreferences,
  saveNotificationPreferences,
  type NotificationPreferences,
} from './preferencesApi'

function daysBeforeLabel(days: number): string {
  if (days === 0) return 'W dniu terminu'
  return days === 1 ? '1 dzień wcześniej' : `${days} dni wcześniej`
}

const DAYS_OPTIONS = Array.from({ length: MAX_DAYS_BEFORE - MIN_DAYS_BEFORE + 1 }, (_, i) => {
  const days = MIN_DAYS_BEFORE + i
  return { value: String(days), label: daysBeforeLabel(days) }
})

const dayFormat = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'long' })

/** Przykład z konkretną datą – przypomnienie pojawia się, gdy termin wpada w okno „dziś + tyle dni”. */
function exampleText(subject: 'task' | 'event', days: number): string {
  const what = subject === 'task' ? 'Zadanie z terminem' : 'Wydarzenie'
  if (days === 0) return 'Przypomnienie pojawi się dopiero w dniu terminu.'
  return `${what} ${dayFormat.format(fromIsoDate(addDays(todayIso(), days)))} przypomni się już dziś.`
}

const LOAD_ERROR = 'Nie udało się wczytać ustawień powiadomień.'

/**
 * Ustawienia powiadomień (SCRUM-99, historyjka SCRUM-60): o czym przypominać (zadania, wydarzenia) i ile dni wcześniej.
 * Zapis na koncie (PUT /api/notification-preferences), więc działa na każdym urządzeniu. Nowe ustawienia obejmują
 * przypomnienia tworzone od teraz – te, które już są na liście, zostają.
 */
export function NotificationSettingsDialog({ onClose }: { onClose: () => void }) {
  const [draft, setDraft] = useState<NotificationPreferences | null>(null)
  const [isDefault, setIsDefault] = useState(false)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<string | null>(null)
  const [attempt, setAttempt] = useState(0)
  const firstFieldRef = useRef<HTMLInputElement>(null)
  const loaded = draft !== null

  // Ustawienia wczytują się po otwarciu okna, więc fokus na pierwsze pole przenosimy dopiero, gdy się pojawi.
  useEffect(() => {
    if (loaded) firstFieldRef.current?.focus()
  }, [loaded])

  useEffect(() => {
    let ignore = false
    getNotificationPreferences()
      .then(({ isDefault: usesDefaults, ...preferences }) => {
        if (ignore) return
        setDraft(preferences)
        setIsDefault(usesDefaults)
        setLoadError(null)
      })
      .catch(() => {
        if (!ignore) setLoadError(LOAD_ERROR)
      })
    return () => {
      ignore = true
    }
  }, [attempt])

  const update = (patch: Partial<NotificationPreferences>) => setDraft((current) => current && { ...current, ...patch })

  const handleSubmit = async (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!draft) return
    setSaving(true)
    setSaveError(null)
    try {
      await saveNotificationPreferences(draft)
      onClose()
    } catch (error) {
      setSaveError(
        error instanceof ApiError && error.status === 400 ? error.message : 'Nie udało się zapisać ustawień. Spróbuj ponownie.',
      )
      setSaving(false)
    }
  }

  const isDefaultDraft =
    draft !== null && (Object.keys(DEFAULT_NOTIFICATION_PREFERENCES) as (keyof NotificationPreferences)[]).every(
      (key) => draft[key] === DEFAULT_NOTIFICATION_PREFERENCES[key],
    )

  return (
    <Dialog
      title="Ustawienia powiadomień"
      description="Wybierz, o czym przypominać i ile wcześniej. Ustawienia zapisują się na Twoim koncie."
      onClose={onClose}
      onSubmit={(event) => void handleSubmit(event)}
      busy={saving}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={saving} className="min-h-11 sm:min-h-0">
            Anuluj
          </Button>
          <Button type="submit" disabled={saving || draft === null} className="min-h-11 sm:min-h-0">
            {saving ? 'Zapisywanie…' : 'Zapisz'}
          </Button>
        </>
      }
    >
      {loadError ? (
        <div className="flex flex-col items-start gap-2">
          <Alert tone="error">{loadError}</Alert>
          <Button variant="secondary" onClick={() => setAttempt((n) => n + 1)} data-autofocus>
            Spróbuj ponownie
          </Button>
        </div>
      ) : draft === null ? (
        <p role="status" className="text-sm text-slate-500">
          Wczytywanie…
        </p>
      ) : (
        <>
          <ReminderSection
            title="Zadania"
            checkboxLabel="Przypominaj o terminach zadań"
            hint="Przypomnienie pojawia się raz na zadanie. Zadania po terminie oznaczamy jako ważne."
            enabled={draft.taskRemindersEnabled}
            daysBefore={draft.taskReminderDaysBefore}
            example={exampleText('task', draft.taskReminderDaysBefore)}
            onEnabledChange={(taskRemindersEnabled) => update({ taskRemindersEnabled })}
            onDaysChange={(taskReminderDaysBefore) => update({ taskReminderDaysBefore })}
            checkboxRef={firstFieldRef}
          />
          <ReminderSection
            title="Wydarzenia z kalendarza"
            checkboxLabel="Przypominaj o wydarzeniach"
            hint="Przy wydarzeniach cyklicznych – osobno o każdym terminie."
            enabled={draft.eventRemindersEnabled}
            daysBefore={draft.eventReminderDaysBefore}
            example={exampleText('event', draft.eventReminderDaysBefore)}
            onEnabledChange={(eventRemindersEnabled) => update({ eventRemindersEnabled })}
            onDaysChange={(eventReminderDaysBefore) => update({ eventReminderDaysBefore })}
          />

          <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
            <Button
              variant="ghost"
              onClick={() => setDraft(DEFAULT_NOTIFICATION_PREFERENCES)}
              disabled={saving || isDefaultDraft}
              className="min-h-11 sm:min-h-0"
            >
              Przywróć domyślne
            </Button>
            <span className="text-xs text-slate-500">
              {isDefault ? 'Teraz obowiązują domyślne: ' : 'Domyślnie: '}zadania i wydarzenia, 3 dni wcześniej.
            </span>
          </div>

          <p className="rounded-md bg-slate-50 px-3 py-2 text-sm text-slate-600">
            Terminy sprawdzamy co godzinę, więc zmiana zadziała przy najbliższym sprawdzeniu. Powiadomienia, które już masz, zostają
            na liście.
          </p>
        </>
      )}

      {saveError && <Alert tone="error">{saveError}</Alert>}
    </Dialog>
  )
}

interface ReminderSectionProps {
  title: string
  checkboxLabel: string
  hint: string
  enabled: boolean
  daysBefore: number
  example: string
  onEnabledChange: (enabled: boolean) => void
  onDaysChange: (days: number) => void
  checkboxRef?: Ref<HTMLInputElement>
}

function ReminderSection({
  title,
  checkboxLabel,
  hint,
  enabled,
  daysBefore,
  example,
  onEnabledChange,
  onDaysChange,
  checkboxRef,
}: ReminderSectionProps) {
  const checkboxId = useId()
  const hintId = useId()

  return (
    <fieldset className="rounded-xl border border-slate-200 px-4 pt-2 pb-4">
      <legend className="px-1 text-sm font-semibold text-slate-900">{title}</legend>
      <div className="flex items-start gap-3">
        <input
          ref={checkboxRef}
          id={checkboxId}
          type="checkbox"
          checked={enabled}
          onChange={(event) => onEnabledChange(event.target.checked)}
          aria-describedby={hintId}
          className="mt-0.5 size-5 shrink-0 cursor-pointer accent-blue-600"
        />
        <div className="min-w-0">
          <label htmlFor={checkboxId} className="cursor-pointer text-sm font-medium text-slate-800">
            {checkboxLabel}
          </label>
          <p id={hintId} className="mt-0.5 text-xs text-slate-500">
            {hint}
          </p>
        </div>
      </div>

      {enabled && (
        <div className="mt-3 pl-8">
          <SelectField
            label="Ile wcześniej"
            options={DAYS_OPTIONS}
            value={String(daysBefore)}
            onChange={(event) => onDaysChange(Number(event.target.value))}
            className="sm:max-w-56"
          />
          <p className="mt-1.5 text-xs text-slate-500">{example}</p>
        </div>
      )}
    </fieldset>
  )
}
