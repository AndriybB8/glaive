import { useEffect, useState } from 'react'
import { NavTabs } from './components/ui/NavTabs'
import { CalendarPage } from './features/calendar/CalendarPage'
import { DashboardPage } from './features/dashboard/DashboardPage'
import { FilesPage } from './features/files/FilesPage'
import { FlashcardsPage } from './features/flashcards/FlashcardsPage'
import { NotesPage } from './features/notes/NotesPage'
import { NotificationsBell } from './features/notifications/NotificationsBell'
import { SchedulesPage } from './features/schedules/SchedulesPage'
import { StudyPage } from './features/study/StudyPage'
import { TodoListsPage } from './features/todo/TodoListsPage'
import {RegisterPage} from "./features/auth/RegisterPage.tsx";
import {LoginPage} from './features/auth/LoginPage'
import { getToken, clearToken } from './lib/authToken'
import { Button } from './components/ui/Button'
import { PomodoroProvider } from './features/pomodoro/PomodoroProvider'
import { PomodoroPage } from './features/pomodoro/PomodoroPage'
import { PomodoroNavBadge } from './features/pomodoro/PomodoroNavBadge'
import { PomodoroAlertToast } from './features/pomodoro/PomodoroAlertToast'
import { clearStoredPomodoro } from './features/pomodoro/pomodoroContext'


const pages = [
  { id: 'pulpit', label: 'Pulpit' },
  { id: 'notatki', label: 'Notatki' },
  { id: 'harmonogramy', label: 'Harmonogramy' },
  { id: 'kalendarz', label: 'Kalendarz' },
  { id: 'listy', label: 'Listy' },
  { id: 'pomodoro', label: 'Pomodoro' },
  { id: 'fiszki', label: 'Fiszki' },
  { id: 'pliki', label: 'Pliki' },
  { id: 'nauka', label: 'Nauka' },
] as const

type PageId = (typeof pages)[number]['id']

function pageFromHash(): PageId {
  const id = window.location.hash.slice(1)
  return pages.find((page) => page.id === id)?.id ?? 'pulpit'
}

// Prosta nawigacja po adresie z „#” (#notatki, #harmonogramy) – odświeżenie strony zostawia ten sam widok.
// Gdy widoków przybędzie albo będą potrzebne podstrony, warto przejść na router.
function App() {
  const [page, setPage] = useState(pageFromHash)
  const [isAuthenticated, setIsAuthenticated] = useState(() => getToken() !== null)
  const [authScreen, setAuthScreen] = useState<'login' | 'register'>('login')

  useEffect(() => {
    const handleHashChange = () => setPage(pageFromHash())
    window.addEventListener('hashchange', handleHashChange)
    return () => window.removeEventListener('hashchange', handleHashChange)
  }, [])

  if (!isAuthenticated) {
    return authScreen === 'login' ? (
      <LoginPage onLoggedIn={() => setIsAuthenticated(true)} onSwitchToRegister={() => setAuthScreen('register')} />
    ) : (
      <RegisterPage onSwitchToLogin={() => setAuthScreen('login')} />
    )
  }

  // PomodoroProvider jest nad zakładkami, żeby timer działał dalej po przejściu do notatek czy harmonogramów.
  return (
    <PomodoroProvider>
      <div className="flex h-dvh flex-col bg-white text-slate-900">
        <NavTabs
          brand="StudyPlanner"
          tabs={pages}
          current={page}
          actions={
            <div className="flex items-center gap-2">
              {page !== 'pomodoro' && <PomodoroNavBadge />}
              <NotificationsBell />
              <Button
                variant="ghost-danger"
                onClick={() => {
                  clearToken()
                  clearStoredPomodoro()
                  setIsAuthenticated(false)
                }}>Wyloguj się</Button>
            </div>
          }
        />
        <div className="min-h-0 flex-1">
          {page === 'pulpit' ? (
            <DashboardPage />
          ) : page === 'harmonogramy' ? (
            <SchedulesPage />
          ) : page === 'kalendarz' ? (
            <CalendarPage />
          ) : page === 'pomodoro' ? (
            <PomodoroPage />
          ) : page === 'listy' ? (
            <TodoListsPage />
          ) : page === 'fiszki' ? (
            <FlashcardsPage />
          ) : page === 'pliki' ? (
            <FilesPage />
          ) : page === 'nauka' ? (
            <StudyPage />
          ) : (
            <NotesPage />
          )}
        </div>
      </div>
      <PomodoroAlertToast />
    </PomodoroProvider>
  )
}

export default App
