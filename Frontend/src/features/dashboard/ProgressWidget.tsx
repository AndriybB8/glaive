import { useCallback, useEffect, useRef, useState } from 'react'
import { Button } from '../../components/ui/Button'
import { IconButton } from '../../components/ui/IconButton'
import { todayIso } from '../calendar/dates'
import { browserTimeZone, getStatisticsSummary } from '../statistics/api'
import type { StatisticsSummary } from '../statistics/types'
import { ProgressBarChart } from './ProgressBarChart'
import { formatFocus, formatFullDay, periodRange, periodTitle, shiftPeriod, type ProgressPeriod } from './progress'
import { plural } from './todayTomorrow'

const PERIODS: { value: ProgressPeriod; label: string }[] = [
  { value: 'week', label: 'Tydzień' },
  { value: 'month', label: 'Miesiąc' },
]

const LOAD_ERROR = 'Nie udało się wczytać statystyk. Sprawdź, czy backend jest uruchomiony.'

function ChevronIcon({ direction }: { direction: 'left' | 'right' }) {
  return (
    <svg viewBox="0 0 20 20" className="size-5" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden>
      <path d={direction === 'left' ? 'm12 5-5 5 5 5' : 'm8 5 5 5-5 5'} />
    </svg>
  )
}

const tasksLabel = (n: number) => `${n} ${plural(n, 'zadanie', 'zadania', 'zadań')}`
const minutesLabel = (minutes: number) => formatFocus(minutes * 60)

/**
 * Widżet „Postępy w nauce” (SCRUM-112, historyjka SCRUM-39): ukończone zadania i czas skupienia w Pomodoro
 * w bieżącym tygodniu albo miesiącu – sumy i wykresy dzień po dniu, z możliwością cofnięcia się do wcześniejszych okresów.
 * Dni liczone w strefie czasowej przeglądarki (GET /api/statistics/summary).
 */
export function ProgressWidget() {
  const [period, setPeriod] = useState<ProgressPeriod>('week')
  const [anchor, setAnchor] = useState(todayIso)
  const [summary, setSummary] = useState<StatisticsSummary | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const requestRef = useRef(0)

  const today = todayIso()
  const range = periodRange(period, anchor)
  const isCurrent = range.from <= today && today <= range.to
  const isLoaded = summary !== null && summary.from === range.from && summary.to === range.to

  const load = useCallback(async (from: string, to: string) => {
    const requestId = ++requestRef.current
    try {
      const next = await getStatisticsSummary(from, to, browserTimeZone())
      if (requestId !== requestRef.current) return
      setSummary(next)
      setLoadError(null)
    } catch {
      if (requestId === requestRef.current) setLoadError(LOAD_ERROR)
    }
  }, [])

  useEffect(() => {
    const requestId = ++requestRef.current
    getStatisticsSummary(range.from, range.to, browserTimeZone())
      .then((next) => {
        if (requestId !== requestRef.current) return
        setSummary(next)
        setLoadError(null)
      })
      .catch(() => {
        if (requestId === requestRef.current) setLoadError(LOAD_ERROR)
      })

    const handleVisible = () => {
      if (document.visibilityState === 'visible') void load(range.from, range.to)
    }
    document.addEventListener('visibilitychange', handleVisible)
    return () => document.removeEventListener('visibilitychange', handleVisible)
  }, [load, range.from, range.to])

  const changePeriod = (next: ProgressPeriod) => {
    setPeriod(next)
    setAnchor(todayIso())
    setLoadError(null)
  }

  const goTo = (nextAnchor: string) => {
    setAnchor(nextAnchor)
    setLoadError(null)
  }

  const shown = isLoaded ? summary : null

  return (
    <section aria-labelledby="progress-title" className="mt-8">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <h2 id="progress-title" className="text-lg font-semibold text-slate-900">
          Postępy w nauce
        </h2>
        <div role="radiogroup" aria-label="Okres statystyk" className="flex rounded-md bg-slate-100 p-0.5">
          {PERIODS.map((option) => (
            <button
              key={option.value}
              type="button"
              role="radio"
              aria-checked={period === option.value}
              onClick={() => changePeriod(option.value)}
              className={`min-h-9 rounded px-3 text-sm sm:min-h-0 sm:py-1 ${
                period === option.value ? 'bg-white font-medium text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              {option.label}
            </button>
          ))}
        </div>
      </div>

      <div className="mb-3 flex flex-wrap items-center gap-2">
        <IconButton label={period === 'week' ? 'Poprzedni tydzień' : 'Poprzedni miesiąc'} touch onClick={() => goTo(shiftPeriod(period, anchor, -1))}>
          <ChevronIcon direction="left" />
        </IconButton>
        <IconButton
          label={period === 'week' ? 'Następny tydzień' : 'Następny miesiąc'}
          touch
          disabled={isCurrent}
          onClick={() => goTo(shiftPeriod(period, anchor, 1))}
        >
          <ChevronIcon direction="right" />
        </IconButton>
        <p aria-live="polite" className="text-sm font-medium text-slate-700">
          {periodTitle(period, range)}
        </p>
        {!isCurrent && (
          <Button variant="secondary" onClick={() => goTo(todayIso())}>
            {period === 'week' ? 'Ten tydzień' : 'Ten miesiąc'}
          </Button>
        )}
      </div>

      {loadError && !shown ? (
        <div className="rounded-xl border border-slate-200 p-4 text-sm text-slate-600">
          <p>{loadError}</p>
          <button type="button" onClick={() => void load(range.from, range.to)} className="mt-2 font-medium text-blue-700 hover:underline">
            Spróbuj ponownie
          </button>
        </div>
      ) : !shown ? (
        <p role="status" className="text-sm text-slate-500">
          Wczytywanie…
        </p>
      ) : (
        <ProgressContent summary={shown} period={period} isCurrent={isCurrent} today={today} />
      )}
    </section>
  )
}

interface ProgressContentProps {
  summary: StatisticsSummary
  period: ProgressPeriod
  isCurrent: boolean
  today: string
}

function ProgressContent({ summary, period, isCurrent, today }: ProgressContentProps) {
  const isEmpty = summary.completedTasks === 0 && summary.focusSeconds === 0 && summary.pomodoroSessions === 0
  const periodName = `${isCurrent ? 'tym' : 'wybranym'} ${period === 'week' ? 'tygodniu' : 'miesiącu'}`

  return (
    <>
      <dl className="grid grid-cols-3 gap-3">
        <StatTile label="Ukończone zadania" value={String(summary.completedTasks)} />
        <StatTile label="Czas skupienia" value={formatFocus(summary.focusSeconds)} />
        <StatTile label="Sesje Pomodoro" value={String(summary.pomodoroSessions)} />
      </dl>

      {isEmpty && (
        <p className="mt-3 text-sm text-slate-500">
          W {periodName} nie ma ukończonych zadań ani sesji Pomodoro.
          {isCurrent && ' Odhacz zadanie albo uruchom timer – postępy pojawią się tutaj.'}
        </p>
      )}

      <div className="mt-4 grid gap-4 md:grid-cols-2">
        <ProgressBarChart
          title="Ukończone zadania dziennie"
          period={period}
          today={today}
          days={summary.days.map((d) => ({ date: d.date, value: d.completedTasks }))}
          formatValue={tasksLabel}
          minimumMax={2}
        />
        <ProgressBarChart
          title="Czas skupienia dziennie (min)"
          period={period}
          today={today}
          days={summary.days.map((d) => ({ date: d.date, value: d.focusSeconds / 60 }))}
          formatValue={minutesLabel}
          minimumMax={30}
        />
      </div>

      <details className="mt-3 text-sm">
        <summary className="cursor-pointer text-slate-600 hover:text-slate-900">Pokaż dane w tabeli</summary>
        <div className="mt-2 overflow-x-auto rounded-xl border border-slate-200">
          <table className="w-full text-left text-sm">
            <thead className="bg-slate-50 text-xs text-slate-600">
              <tr>
                <th scope="col" className="px-3 py-2 font-medium">Dzień</th>
                <th scope="col" className="px-3 py-2 text-right font-medium">Ukończone zadania</th>
                <th scope="col" className="px-3 py-2 text-right font-medium">Czas skupienia</th>
                <th scope="col" className="px-3 py-2 text-right font-medium">Sesje Pomodoro</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 tabular-nums">
              {summary.days.map((day) => (
                <tr key={day.date} className={day.date === today ? 'bg-blue-50/50' : undefined}>
                  <th scope="row" className="px-3 py-1.5 font-normal text-slate-700 first-letter:uppercase">
                    {formatFullDay(day.date)}
                  </th>
                  <td className="px-3 py-1.5 text-right">{day.completedTasks}</td>
                  <td className="px-3 py-1.5 text-right">{formatFocus(day.focusSeconds)}</td>
                  <td className="px-3 py-1.5 text-right">{day.pomodoroSessions}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </details>
    </>
  )
}

function StatTile({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl border border-slate-200 bg-white px-4 py-3">
      <dt className="text-xs text-slate-500 sm:text-sm">{label}</dt>
      <dd className="mt-1 text-lg font-semibold sm:text-xl text-slate-900 tabular-nums">{value}</dd>
    </div>
  )
}
