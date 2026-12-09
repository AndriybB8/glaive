import { useEffect, useState } from 'react'
import { Button } from '../../components/ui/Button'
import { ApiError } from '../../lib/http'
import { formatUpdatedAt } from '../notes/formatDate'
import { deleteDeck, deleteFlashcard, getDeck } from './api'
import { ConfirmDeleteDialog } from './ConfirmDeleteDialog'
import { flashcardCountLabel } from './flashcardRules'
import { FlashcardItem } from './FlashcardItem'
import type { Flashcard, FlashcardDeckWithCards } from './types'

interface DeckViewProps {
  deckId: string
  /** Dane, które już mamy (np. wynik generowania) – wtedy nie pobieramy talii drugi raz. */
  initial?: FlashcardDeckWithCards
  /** Talia przed chwilą wygenerowana – pokazujemy podpowiedź, żeby ją przejrzeć. */
  justGenerated?: boolean
  onBack: () => void
  onDeckDeleted: (deckId: string) => void
}

type Pending = { kind: 'deck' } | { kind: 'card'; card: Flashcard; position: number }

/** Podgląd talii: wszystkie fiszki z możliwością ręcznej poprawki i usunięcia (SCRUM-124). */
export function DeckView({ deckId, initial, justGenerated = false, onBack, onDeckDeleted }: DeckViewProps) {
  const [data, setData] = useState<FlashcardDeckWithCards | null>(initial ?? null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [missing, setMissing] = useState(false)
  const [pending, setPending] = useState<Pending | null>(null)
  const [showGeneratedHint, setShowGeneratedHint] = useState(justGenerated)
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    if (initial && reloadKey === 0) return
    let ignore = false
    getDeck(deckId)
      .then((result) => {
        if (!ignore) setData(result)
      })
      .catch((err: unknown) => {
        if (ignore) return
        if (err instanceof ApiError && err.status === 404) setMissing(true)
        else setLoadError('Nie udało się wczytać talii. Sprawdź, czy backend jest uruchomiony.')
      })
    return () => {
      ignore = true
    }
  }, [deckId, initial, reloadKey])

  const replaceCard = (card: Flashcard) =>
    setData((current) => current && { ...current, flashcards: current.flashcards.map((c) => (c.id === card.id ? card : c)) })

  const removeCard = (cardId: string) =>
    setData((current) => current && { ...current, flashcards: current.flashcards.filter((c) => c.id !== cardId) })

  const backButton = (
    <Button variant="ghost" onClick={onBack} className="-ml-2 min-h-11 sm:min-h-0">
      ← Wszystkie talie
    </Button>
  )

  if (missing) {
    return (
      <div className="pt-4">
        {backButton}
        <p className="mt-4 text-sm text-slate-600">Tej talii już nie ma – mogła zostać usunięta razem z plikiem albo w innej karcie.</p>
      </div>
    )
  }

  if (loadError) {
    return (
      <div className="pt-4">
        {backButton}
        <p className="mt-4 text-sm text-slate-600">{loadError}</p>
        <button
          type="button"
          onClick={() => {
            setLoadError(null)
            setReloadKey((key) => key + 1)
          }}
          className="mt-2 text-sm font-medium text-blue-700 hover:underline"
        >
          Spróbuj ponownie
        </button>
      </div>
    )
  }

  if (!data) {
    return (
      <div className="pt-4">
        {backButton}
        <p role="status" className="mt-4 text-sm text-slate-500">
          Wczytywanie talii…
        </p>
      </div>
    )
  }

  const { deck, flashcards } = data

  return (
    <div className="pt-4">
      {backButton}
      <header className="mt-2 flex flex-wrap items-start gap-x-3 gap-y-2">
        <div className="min-w-0 flex-1">
          <h1 className="text-lg font-semibold break-words">{deck.name}</h1>
          <p className="text-sm text-slate-500">
            {flashcardCountLabel(flashcards.length)} · utworzono {formatUpdatedAt(deck.createdAt)}
          </p>
        </div>
        <Button variant="ghost-danger" onClick={() => setPending({ kind: 'deck' })} className="min-h-11 sm:min-h-0">
          Usuń talię
        </Button>
      </header>

      {showGeneratedHint && (
        <div className="mt-4 flex items-start gap-3 rounded-lg border border-blue-200 bg-blue-50 px-3 py-2 text-sm text-blue-900" role="status">
          <p className="flex-1">
            Wygenerowano {flashcardCountLabel(flashcards.length)}. Przejrzyj je – fiszki tworzy model AI, więc mogą wymagać poprawek. Popraw
            treść ikoną ołówka albo usuń zbędne.
          </p>
          <button type="button" onClick={() => setShowGeneratedHint(false)} className="shrink-0 font-medium hover:underline">
            OK
          </button>
        </div>
      )}

      {flashcards.length === 0 ? (
        <p className="mt-6 text-sm text-slate-600">Ta talia nie ma już żadnych fiszek.</p>
      ) : (
        <ol aria-label="Fiszki w talii" className="mt-4 flex flex-col gap-3">
          {flashcards.map((card, index) => (
            <FlashcardItem
              key={card.id}
              deckId={deck.id}
              card={card}
              position={index + 1}
              onChanged={replaceCard}
              onGone={removeCard}
              onDeleteRequest={(c) => setPending({ kind: 'card', card: c, position: index + 1 })}
            />
          ))}
        </ol>
      )}

      {pending?.kind === 'deck' && (
        <ConfirmDeleteDialog
          title={`Usunąć talię „${deck.name}”?`}
          description={`Usuniesz ${flashcardCountLabel(flashcards.length)} i postęp nauki tej talii. Plik źródłowy zostanie. Tej operacji nie można cofnąć.`}
          confirmLabel="Usuń talię"
          errorMessage="Nie udało się usunąć talii."
          onDelete={() => deleteDeck(deck.id)}
          onClose={() => setPending(null)}
          onDeleted={() => {
            setPending(null)
            onDeckDeleted(deck.id)
          }}
        />
      )}
      {pending?.kind === 'card' && (
        <ConfirmDeleteDialog
          title={`Usunąć fiszkę ${pending.position}?`}
          description={`„${pending.card.question}” zniknie z talii razem z postępem nauki. Tej operacji nie można cofnąć.`}
          confirmLabel="Usuń fiszkę"
          errorMessage="Nie udało się usunąć fiszki."
          onDelete={() => deleteFlashcard(deck.id, pending.card.id)}
          onClose={() => setPending(null)}
          onDeleted={() => {
            removeCard(pending.card.id)
            setPending(null)
          }}
        />
      )}
    </div>
  )
}
