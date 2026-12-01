import { ImportantNotificationsWidget } from './ImportantNotificationsWidget'
import { ProgressWidget } from './ProgressWidget'
import { TodayTomorrowWidget } from './TodayTomorrowWidget'

/**
 * Zakładka „Pulpit” (epik Dashboard): strona startowa z najważniejszymi rzeczami na teraz.
 * Widżety: „Dziś i jutro” (SCRUM-79), „Ważne powiadomienia” (SCRUM-88) i „Postępy w nauce” (SCRUM-39).
 */
export function DashboardPage() {
  return (
    <div className="h-full overflow-y-auto bg-white text-slate-900">
      <main className="mx-auto w-full max-w-5xl px-4 pb-16 sm:px-8">
        <header className="pt-5 pb-4">
          <h1 className="text-lg font-semibold">Pulpit</h1>
        </header>
        <TodayTomorrowWidget />
        <ImportantNotificationsWidget />
        <ProgressWidget />
      </main>
    </div>
  )
}
