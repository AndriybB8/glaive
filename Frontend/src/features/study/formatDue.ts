const dayFormat = new Intl.DateTimeFormat('pl-PL', { weekday: 'long', day: 'numeric', month: 'long' })

function startOfDay(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime()
}

/** Kiedy następna powtórka: „jutro”, „pojutrze”, „za 5 dni (piątek, 12 grudnia)”. Termin dziś – „dziś”. */
export function formatNextReview(iso: string, now: Date = new Date()): string {
  const date = new Date(iso)
  const days = Math.round((startOfDay(date) - startOfDay(now)) / 86_400_000)
  if (days <= 0) return 'dziś'
  if (days === 1) return 'jutro'
  if (days === 2) return 'pojutrze'
  return `za ${days} dni (${dayFormat.format(date)})`
}

/** „1 fiszka”, „3 fiszki”, „5 fiszek”. */
export function cardsLabel(count: number): string {
  const lastTwo = count % 100
  const last = count % 10
  if (count === 1) return '1 fiszka'
  if (last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)) return `${count} fiszki`
  return `${count} fiszek`
}
