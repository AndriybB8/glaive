const relative = new Intl.RelativeTimeFormat('pl-PL', { numeric: 'auto' })
const timeFormat = new Intl.DateTimeFormat('pl-PL', { hour: '2-digit', minute: '2-digit' })
const dateFormat = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short' })
const dateYearFormat = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short', year: 'numeric' })

const MINUTE = 60_000
const HOUR = 60 * MINUTE

function startOfDay(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime()
}

/**
 * Kiedy powstało powiadomienie, po ludzku: „przed chwilą”, „5 minut temu”, „3 godziny temu”, „wczoraj, 14:05”,
 * „12 lis, 09:30”, a z innego roku „12 lis 2025”.
 */
export function formatNotificationTime(iso: string, now: Date = new Date()): string {
  const date = new Date(iso)
  const diff = now.getTime() - date.getTime()

  if (diff < MINUTE) return 'przed chwilą'
  if (diff < HOUR) return relative.format(-Math.floor(diff / MINUTE), 'minute')

  const daysAgo = Math.round((startOfDay(now) - startOfDay(date)) / (24 * HOUR))
  if (daysAgo === 0) return relative.format(-Math.floor(diff / HOUR), 'hour')
  if (daysAgo === 1) return `wczoraj, ${timeFormat.format(date)}`
  if (date.getFullYear() === now.getFullYear()) return `${dateFormat.format(date)}, ${timeFormat.format(date)}`
  return dateYearFormat.format(date)
}
