import { useCallback, useEffect, useState } from 'react'
import { Badge } from '../../components/ui/Badge'
import { Button } from '../../components/ui/Button'
import { getStudyDecks } from './api'
import { cardsLabel, formatNextReview } from './formatDue'
import { StudySessionView } from './StudySessionView'
import type { StudyDeckSummary } from './types'

const LOAD_ERROR = 'Nie udało się wczytać talii. Sprawdź, czy backend jest uruchomiony.'

/**
 * Zakładka „Nauka” (SCRUM-125, historyjka SCRUM-42): wybór talii fiszek i sesja nauki na dziś
 * (powtórki rozłożone w czasie, SM-2 – SCRUM-126).
 */
export function StudyPage() {
  const [decks, setDecks] = useState<StudyDeckSummary[] | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [activeDeck, setActiveDeck] = useState<StudyDeckSummary | null>(null)

  const reload = useCallback(async () => {
    try {
      setDecks(await getStudyDecks())
      setLoadError(null)
    } catch {
      setLoadError(LOAD_ERROR)
    }
  }, [])

  useEffect(() => {
    let ignore = false
    getStudyDecks()
      .then((result) => {
        if (!ignore) setDecks(result)
      })
      .catch(() => {
        if (!ignore) setLoadError(LOAD_ERROR)
      })
    return () => {
      ignore = true
    }
  }, [])

  if (activeDeck) {
    return (
      <StudySessionView
        deck={activeDeck}
        onExit={() => {
          setActiveDeck(null)
          // Liczniki talii zmieniły się po odpowiedziach.
          void reload()
        }}
      />
    )
  }

  return (
    <div className="h-full overflow-y-auto bg-white text-slate-900">
      <main className="mx-auto w-full max-w-3xl px-4 pb-16 sm:px-8">
        <header className="pt-5 pb-4">
          <h1 className="text-lg font-semibold">Nauka</h1>
          <p className="mt-1 text-sm text-slate-600">
            Wybierz talię fiszek. Fiszki, które znasz, wracają coraz rzadziej, a te, których nie znasz – jeszcze w tej samej sesji.
          </p>
        </header>

        {loadError && !decks ? (
          <div className="rounded-xl border border-slate-200 p-4 text-sm text-slate-600">
            <p>{loadError}</p>
            <button type="button" onClick={() => void reload()} className="mt-2 font-medium text-blue-700 hover:underline">
              Spróbuj ponownie
            </button>
          </div>
        ) : !decks ? (
          <p role="status" className="text-sm text-slate-500">
            Wczytywanie…
          </p>
        ) : decks.length === 0 ? (
          <div className="rounded-xl border border-dashed border-slate-300 p-6 text-center text-sm text-slate-600">
            <p className="font-medium text-slate-800">Nie masz jeszcze żadnej talii fiszek.</p>
            <p className="mt-1">
              Talie powstają z materiałów dodanych w zakładce{' '}
              <a href="#pliki" className="font-medium text-blue-700 hover:underline">
                Pliki
              </a>
              . Gdy jakaś powstanie, pojawi się tutaj.
            </p>
          </div>
        ) : (
          <ul className="grid gap-3">
            {decks.map((deck) => (
              <DeckRow key={deck.deckId} deck={deck} onStudy={() => setActiveDeck(deck)} />
            ))}
          </ul>
        )}
      </main>
    </div>
  )
}

function DeckRow({ deck, onStudy }: { deck: StudyDeckSummary; onStudy: () => void }) {
  const toStudy = deck.newCount + deck.dueCount

  return (
    <li className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 bg-white px-4 py-3">
      <div className="min-w-0">
        <h2 className="truncate text-base font-medium text-slate-900">{deck.name}</h2>
        <div className="mt-1 flex flex-wrap items-center gap-1.5 text-xs text-slate-500">
          {deck.dueCount > 0 && <Badge tone="blue">Do powtórki: {deck.dueCount}</Badge>}
          {deck.newCount > 0 && <Badge tone="neutral">Nowe: {deck.newCount}</Badge>}
          <span>Razem {cardsLabel(deck.totalCount)}</span>
        </div>
        {toStudy === 0 && deck.totalCount > 0 && (
          <p className="mt-1 text-xs text-slate-500">
            Na dziś wszystko powtórzone{deck.nextDueAt ? ` – następna powtórka ${formatNextReview(deck.nextDueAt)}.` : '.'}
          </p>
        )}
      </div>
      <Button
        variant={toStudy === 0 ? 'secondary' : 'primary'}
        onClick={onStudy}
        disabled={toStudy === 0}
        className="min-h-11 sm:min-h-0"
        aria-label={toStudy === 0 ? `${deck.name}: nic do nauki na dziś` : `Ucz się: ${deck.name}`}
      >
        {toStudy === 0 ? 'Nic na dziś' : `Ucz się (${toStudy})`}
      </Button>
    </li>
  )
}
