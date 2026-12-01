import { useId, useState, type KeyboardEvent } from 'react'
import { axisLabel, formatFullDay, niceMax, showAxisLabel, type ProgressPeriod } from './progress'

export interface ChartDay {
  date: string
  value: number
}

interface ProgressBarChartProps {
  title: string
  period: ProgressPeriod
  days: ChartDay[]
  /** "yyyy-MM-dd" – dzisiejszy podpis jest pogrubiony, dni po nim są jeszcze przed nami. */
  today: string
  /** Wartość w dymku i na osi, np. „3 zadania”, „25 min”. */
  formatValue: (value: number) => string
  /** Krótki podpis osi, np. „25” zamiast „25 min”. */
  formatTick?: (value: number) => string
  /** Najmniejsza górna granica osi, żeby kilka małych wartości nie wypełniało całego wykresu. */
  minimumMax?: number
}

/**
 * Wykres słupkowy jednej miary dzień po dniu (bez biblioteki – zwykłe divy). Jedna seria, więc bez legendy:
 * co pokazuje, mówi tytuł. Najechanie albo strzałki (po wejściu Tabem) pokazują dymek z dniem i wartością;
 * te same liczby są w tabeli pod wykresami.
 */
export function ProgressBarChart({ title, period, days, today, formatValue, formatTick = String, minimumMax = 1 }: ProgressBarChartProps) {
  const titleId = useId()
  const [active, setActive] = useState<number | null>(null)

  const max = niceMax(Math.max(0, ...days.map((d) => d.value)), minimumMax)
  const ticks = Number.isInteger(max / 2) ? [max, max / 2, 0] : [max, 0]
  const activeDay = active === null ? null : days[active]

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    const last = days.length - 1
    const current = active ?? Math.max(0, days.findIndex((d) => d.date === today))
    const next =
      event.key === 'ArrowLeft' ? Math.max(0, current - 1)
      : event.key === 'ArrowRight' ? Math.min(last, current + 1)
      : event.key === 'Home' ? 0
      : event.key === 'End' ? last
      : null
    if (next === null) return
    event.preventDefault()
    setActive(next)
  }

  const describe = (day: ChartDay) =>
    day.date > today ? `${formatFullDay(day.date)}: jeszcze przed nami` : `${formatFullDay(day.date)}: ${formatValue(day.value)}`

  return (
    <figure className="min-w-0 rounded-xl border border-slate-200 bg-white p-4">
      <figcaption id={titleId} className="text-sm font-medium text-slate-700">
        {title}
      </figcaption>

      <div className="mt-8 flex gap-2">
        {/* Oś Y: podpisy wyrównane do linii siatki. */}
        <div aria-hidden="true" className="relative h-36 w-9 shrink-0 text-right text-[11px] text-slate-500 tabular-nums">
          {ticks.map((tick) => (
            <span key={tick} className="absolute right-0 -translate-y-1/2" style={{ top: `${100 - (tick / max) * 100}%` }}>
              {formatTick(tick)}
            </span>
          ))}
        </div>

        <div className="min-w-0 flex-1">
          <div
            role="group"
            aria-labelledby={titleId}
            aria-describedby={`${titleId}-hint`}
            tabIndex={0}
            onKeyDown={handleKeyDown}
            onFocus={() => setActive((current) => current ?? Math.max(0, days.findIndex((d) => d.date === today)))}
            onBlur={() => setActive(null)}
            onPointerLeave={() => setActive(null)}
            className="relative h-36 rounded-sm focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-blue-600"
          >
            {ticks.map((tick) => (
              <div
                key={tick}
                aria-hidden="true"
                className={`absolute inset-x-0 h-px ${tick === 0 ? 'bg-slate-300' : 'bg-slate-100'}`}
                style={{ top: `${100 - (tick / max) * 100}%` }}
              />
            ))}

            <div className="absolute inset-0 flex items-end gap-0.5">
              {days.map((day, index) => {
                const height = (day.value / max) * 100
                return (
                  <div
                    key={day.date}
                    aria-hidden="true"
                    onPointerEnter={() => setActive(index)}
                    className={`flex h-full min-w-0 flex-1 items-end justify-center rounded-t-sm ${active === index ? 'bg-slate-50' : ''}`}
                  >
                    {day.value > 0 && (
                      <div
                        className={`w-full max-w-6 rounded-t-[4px] ${active === index ? 'bg-blue-500' : 'bg-blue-600'}`}
                        style={{ height: `max(${height}%, 2px)` }}
                      />
                    )}
                  </div>
                )
              })}
            </div>

            {activeDay && active !== null && (
              <div
                aria-hidden="true"
                className="pointer-events-none absolute -top-1 z-10 rounded-md bg-slate-900 px-2 py-1 text-xs whitespace-nowrap text-white shadow-md"
                style={{
                  left: `${((active + 0.5) / days.length) * 100}%`,
                  transform: `translate(${active / days.length < 0.2 ? '-15%' : active / days.length > 0.8 ? '-85%' : '-50%'}, -100%)`,
                }}
              >
                <span className="font-semibold">{activeDay.date > today ? '—' : formatValue(activeDay.value)}</span>
                <span className="ml-1.5 text-slate-300">{formatFullDay(activeDay.date)}</span>
              </div>
            )}
          </div>

          {/* Oś X. */}
          <div aria-hidden="true" className="mt-1 flex gap-0.5 text-[11px] text-slate-500">
            {days.map((day) => (
              <span
                key={day.date}
                className={`min-w-0 flex-1 text-center whitespace-nowrap ${day.date === today ? 'font-semibold text-slate-900' : day.date > today ? 'text-slate-300' : ''}`}
              >
                {showAxisLabel(period, day.date) ? axisLabel(period, day.date) : day.date === today ? '•' : ''}
              </span>
            ))}
          </div>
        </div>
      </div>

      <p id={`${titleId}-hint`} className="sr-only">
        Strzałki w lewo i w prawo przechodzą między dniami.
      </p>
      <p role="status" className="sr-only">
        {activeDay ? describe(activeDay) : ''}
      </p>
    </figure>
  )
}
