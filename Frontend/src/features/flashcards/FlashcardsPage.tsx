import { useCallback, useEffect, useState } from 'react'
import { Button } from '../../components/ui/Button'
import { PlusIcon } from '../../components/ui/icons'
import { formatUpdatedAt } from '../notes/formatDate'
import { getDecks } from './api'
import { DeckView } from './DeckView'
import { GenerateDeckDialog } from './GenerateDeckDialog'
import type { FlashcardDeck, FlashcardDeckWithCards } from './types'

const LOAD_ERROR = 'Nie udało się wczytać talii. Sprawdź, czy backend jest uruchomiony.'

interface OpenDeck {
  id: string
  initial?: FlashcardDeckWithCards
  justGenerated?: boolean
}

/**
 * Zakładka „Fiszki” (SCRUM-124): lista talii, generowanie talii z wgranego pliku oraz podgląd i ręczna edycja fiszek.
 * Nauka fiszek (powtórki SM-2) jest w osobnym widoku (SCRUM-125).
 */
export function FlashcardsPage() {
  const [decks, setDecks] = useState<FlashcardDeck[] | null>(null)
  const [listError, setListError] = useState<string | null>(null)
  const [open, setOpen] = useState<OpenDeck | null>(null)
  const [generateOpen, setGenerateOpen] = useState(false)

  const loadDecks = useCallback(async () => {
    try {
      setListError(null)
      setDecks(await getDecks())
    } catch {
      setListError(LOAD_ERROR)
    }
  }, [])

  useEffect(() => {
    let ignore = false
    getDecks()
      .then((result) => {
        if (!ignore) setDecks(result)
      })
      .catch(() => {
        if (!ignore) setListError(LOAD_ERROR)
      })
    return () => {
      ignore = true
    }
  }, [])

  const handleGenerated = (result: FlashcardDeckWithCards) => {
    setGenerateOpen(false)
    setDecks((current) => [result.deck, ...(current ?? []).filter((d) => d.id !== result.deck.id)])
    setOpen({ id: result.deck.id, initial: result, justGenerated: true })
  }

  const handleDeckDeleted = (deckId: string) => {
    setDecks((current) => current?.filter((d) => d.id !== deckId) ?? current)
    setOpen(null)
  }

  return (
    <div className="h-full overflow-y-auto bg-white text-slate-900">
      <main className="mx-auto w-full max-w-3xl px-4 pb-16 sm:px-8">
        {open ? (
          <DeckView
            key={open.id}
            deckId={open.id}
            initial={open.initial}
            justGenerated={open.justGenerated}
            onBack={() => setOpen(null)}
            onDeckDeleted={handleDeckDeleted}
          />
        ) : (
          <>
            <header className="flex flex-wrap items-center justify-between gap-3 pt-5 pb-1">
              <h1 className="text-lg font-semibold">Fiszki</h1>
              <Button onClick={() => setGenerateOpen(true)} className="min-h-11 gap-1.5 sm:min-h-0">
                <PlusIcon />
                Generuj z pliku
              </Button>
            </header>
            <p className="mb-4 text-sm text-slate-600">
              Talie fiszek wygenerowane z Twoich plików. Otwórz talię, żeby przejrzeć fiszki i poprawić je ręcznie.
            </p>

            {listError ? (
              <div className="text-sm text-slate-600">
                <p>{listError}</p>
                <button type="button" onClick={() => void loadDecks()} className="mt-2 font-medium text-blue-700 hover:underline">
                  Spróbuj ponownie
                </button>
              </div>
            ) : decks === null ? (
              <p role="status" className="text-sm text-slate-500">
                Wczytywanie…
              </p>
            ) : decks.length === 0 ? (
              <p className="text-sm text-slate-600">
                Nie masz jeszcze talii. Wybierz „Generuj z pliku”, żeby utworzyć pierwszą z materiałów w zakładce{' '}
                <a href="#pliki" className="font-medium text-blue-700 hover:underline">
                  Pliki
                </a>
                .
              </p>
            ) : (
              <ul aria-label="Talie fiszek" className="divide-y divide-slate-200 overflow-hidden rounded-lg border border-slate-200">
                {decks.map((deck) => (
                  <li key={deck.id}>
                    <button
                      type="button"
                      onClick={() => setOpen({ id: deck.id })}
                      className="flex w-full items-center gap-3 px-3 py-3 text-left hover:bg-slate-50 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-blue-600"
                    >
                      <span className="min-w-0 flex-1">
                        <span className="block truncate text-sm font-medium" title={deck.name}>
                          {deck.name}
                        </span>
                        <span className="block text-xs text-slate-500">utworzono {formatUpdatedAt(deck.createdAt)}</span>
                      </span>
                      <span aria-hidden="true" className="text-slate-400">
                        ›
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </>
        )}
      </main>

      {generateOpen && <GenerateDeckDialog onClose={() => setGenerateOpen(false)} onGenerated={handleGenerated} />}
    </div>
  )
}
