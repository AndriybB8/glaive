import { addDays, fromIsoDate, startOfWeek, toIsoDate } from '../calendar/dates'

export type ProgressPeriod = 'week' | 'month'

export interface PeriodRange {
  from: string
  to: string
}

/** Tydzień (pon–nd) albo miesiąc kalendarzowy, w którym leży dzień `anchor` ("yyyy-MM-dd"). */
export function periodRange(period: ProgressPeriod, anchor: string): PeriodRange {
  if (period === 'week') {
    const from = startOfWeek(anchor)
    return { from, to: addDays(from, 6) }
  }
  const date = fromIsoDate(anchor)
  return {
    from: toIsoDate(new Date(date.getFullYear(), date.getMonth(), 1)),
    to: toIsoDate(new Date(date.getFullYear(), date.getMonth() + 1, 0)),
  }
}

/** Pierwszy dzień poprzedniego (-1) albo następnego (1) okresu. */
export function shiftPeriod(period: ProgressPeriod, anchor: string, direction: 1 | -1): string {
  if (period === 'week') return addDays(startOfWeek(anchor), 7 * direction)
  const date = fromIsoDate(anchor)
  return toIsoDate(new Date(date.getFullYear(), date.getMonth() + direction, 1))
}

const monthFormat = new Intl.DateTimeFormat('pl-PL', { month: 'long', year: 'numeric' })
const dayMonthFormat = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short' })
const dayMonthYearFormat = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short', year: 'numeric' })

/** „Listopad 2026” albo „30 lis – 6 gru 2026” / „1–7 gru 2026”. */
export function periodTitle(period: ProgressPeriod, range: PeriodRange): string {
  const start = fromIsoDate(range.from)
  const end = fromIsoDate(range.to)
  if (period === 'month') {
    const text = monthFormat.format(start)
    return text.charAt(0).toUpperCase() + text.slice(1)
  }
  if (start.getMonth() === end.getMonth()) return `${start.getDate()}–${dayMonthYearFormat.format(end)}`
  if (start.getFullYear() === end.getFullYear()) return `${dayMonthFormat.format(start)} – ${dayMonthYearFormat.format(end)}`
  return `${dayMonthYearFormat.format(start)} – ${dayMonthYearFormat.format(end)}`
}

const weekdayShort = new Intl.DateTimeFormat('pl-PL', { weekday: 'short' })
const fullDay = new Intl.DateTimeFormat('pl-PL', { weekday: 'long', day: 'numeric', month: 'long' })

/** Podpis pod słupkiem: w tygodniu „pon”, w miesiącu numer dnia. */
export function axisLabel(period: ProgressPeriod, iso: string): string {
  const date = fromIsoDate(iso)
  return period === 'week' ? weekdayShort.format(date).replace('.', '') : String(date.getDate())
}

/** W miesiącu podpisujemy tylko 1., 5., 10. … dzień, żeby podpisy się nie zlewały. */
export function showAxisLabel(period: ProgressPeriod, iso: string): boolean {
  if (period === 'week') return true
  const day = fromIsoDate(iso).getDate()
  return day === 1 || day % 5 === 0
}

/** „poniedziałek, 1 grudnia”. */
export function formatFullDay(iso: string): string {
  return fullDay.format(fromIsoDate(iso))
}

/** Czas skupienia: „0 min”, „45 min”, „2 h”, „1 h 25 min”. */
export function formatFocus(seconds: number): string {
  const minutes = Math.round(seconds / 60)
  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60
  if (hours === 0) return `${rest} min`
  return rest === 0 ? `${hours} h` : `${hours} h ${rest} min`
}

/** Górna granica osi: „ładna” liczba (1, 2, 5 × 10ⁿ) nie mniejsza niż max, co najmniej `minimum`. */
export function niceMax(max: number, minimum = 1): number {
  const value = Math.max(max, minimum)
  const magnitude = 10 ** Math.floor(Math.log10(value))
  const step = [1, 2, 5, 10].find((s) => s * magnitude >= value) ?? 10
  return step * magnitude
}
