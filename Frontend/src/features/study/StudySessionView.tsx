import { useCallback, useEffect, useRef, useState, type ReactNode, type Ref } from 'react'
import { Alert } from '../../components/ui/Alert'
import { Badge } from '../../components/ui/Badge'
import { Button } from '../../components/ui/Button'
import { ProgressBar } from '../../components/ui/ProgressBar'
import { ApiError } from '../../lib/http'
import { getStudySession, reviewFlashcard } from './api'
import { cardsLabel, formatNextReview } from './formatDue'
import type { StudyCard, StudyDeckSummary, StudySession } from './types'

interface StudySessionViewProps {
  deck: StudyDeckSummary
  onExit: () => void
}

interface Tally {
  known: number
  unknown: number
}

/** Skróty klawiaturowe działają, gdy fokus nie jest w polu tekstowym i bez Ctrl/Alt/Cmd. */
function isTypingTarget(target: EventTarget | null): boolean {
  return target instanceof HTMLElement && (target.isContentEditable || ['INPUT', 'TEXTAREA', 'SELECT'].includes(target.tagName))
}

/**
 * Sesja nauki talii (SCRUM-125): fiszka pytaniem do góry, kliknięcie (albo Spacja) ją odwraca, potem ocena „wiem” / „nie wiem”.
 * Każda ocena od razu trafia do backendu (SM-2 wyznacza następną powtórkę). „Nie wiem” odkłada fiszkę na koniec kolejki –
 * wraca jeszcze w tej sesji, aż padnie „wiem”. Skróty: Spacja/Enter – odwróć, 1 lub ← – nie wiem, 2 lub → – wiem.
 */
export function StudySessionView({ deck, onExit }: StudySessionViewProps) {
  const [session, setSession] = useState<StudySession | null>(null)
  const [queue, setQueue] = useState<StudyCard[]>([])
  /** Ile kart przeszło przez ekran – klucz karty, żeby nowa fiszka pojawiała się pytaniem do góry, bez animacji obrotu. */
  const [step, setStep] = useState(0)
  const [flipped, setFlipped] = useState(false)
  const [tally, setTally] = useState<Tally>({ known: 0, unknown: 0 })
  /** Fiszki z odpowiedzią „wiem” w tej sesji – do paska postępu. */
  const [doneCount, setDoneCount] = useState(0)
  const [saving, setSaving] = useState(false)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [saveError, setSaveError] = useState<string | null>(null)
  const [nextDueAt, setNextDueAt] = useState<string | null>(null)
  const [announcement, setAnnouncement] = useState('')
  const cardRef = useRef<HTMLButtonElement>(null)

  const load = useCallback(async () => {
    try {
      const result = await getStudySession(deck.deckId)
      setSession(result)
      setQueue(result.cards)
      setNextDueAt(result.nextDueAt)
      setLoadError(null)
    } catch (error) {
      setLoadError(
        error instanceof ApiError && error.status === 404
          ? 'Tej talii już nie ma – mogła zostać usunięta.'
          : 'Nie udało się wczytać fiszek. Spróbuj ponownie.',
      )
    }
  }, [deck.deckId])

  useEffect(() => {
    let ignore = false
    getStudySession(deck.deckId)
      .then((result) => {
        if (ignore) return
        setSession(result)
        setQueue(result.cards)
        setNextDueAt(result.nextDueAt)
      })
      .catch((error: unknown) => {
        if (ignore) return
        setLoadError(
          error instanceof ApiError && error.status === 404
            ? 'Tej talii już nie ma – mogła zostać usunięta.'
            : 'Nie udało się wczytać fiszek. Spróbuj ponownie.',
        )
      })
    return () => {
      ignore = true
    }
  }, [deck.deckId])

  const current = queue[0] ?? null
  const finished = session !== null && current === null
  const total = doneCount + new Set(queue.map((c) => c.id)).size

  // Fokus na fiszkę na starcie sesji i po każdej odpowiedzi (nowa fiszka to nowy element – inny klucz),
  // żeby czytnik ekranu od razu przeczytał pytanie, a klawiatura działała bez szukania przycisku.
  const hasSession = session !== null
  useEffect(() => {
    cardRef.current?.focus()
  }, [step, hasSession])

  // Po skończeniu kolejki pobieramy stan talii jeszcze raz – termin następnej powtórki zmienił się po odpowiedziach.
  useEffect(() => {
    if (!finished) return
    let ignore = false
    getStudySession(deck.deckId)
      .then((result) => {
        if (ignore) return
        setNextDueAt(result.nextDueAt)
        // Fiszki dodane albo zaległe z innej karty – można uczyć się dalej.
        if (result.cards.length > 0) setQueue(result.cards)
      })
      .catch(() => undefined)
    return () => {
      ignore = true
    }
  }, [finished, deck.deckId])

  const flip = useCallback(() => {
    if (!current || saving || flipped) return
    setFlipped(true)
    setAnnouncement(`Odpowiedź: ${current.answer}`)
  }, [current, saving, flipped])

  const answer = useCallback(
    async (known: boolean) => {
      if (!current || !flipped || saving) return
      setSaving(true)
      setSaveError(null)
      try {
        const result = await reviewFlashcard(current.id, known)
        setTally((t) => (known ? { ...t, known: t.known + 1 } : { ...t, unknown: t.unknown + 1 }))
        if (known) {
          setDoneCount((n) => n + 1)
          setQueue((q) => q.slice(1))
          setAnnouncement(`Zapisano: wiem. Następna powtórka ${formatNextReview(result.dueAt)}.`)
        } else {
          // Jak w SM-2: „nie wiem” – fiszka wraca na koniec dzisiejszej kolejki.
          setQueue((q) => [...q.slice(1), q[0]])
          setAnnouncement('Zapisano: nie wiem. Fiszka wróci jeszcze w tej sesji.')
        }
      } catch (error) {
        if (error instanceof ApiError && error.status === 404) {
          // Fiszkę usunięto w międzyczasie (np. w edycji talii) – pomijamy ją.
          setQueue((q) => q.filter((c) => c.id !== current.id))
          setAnnouncement('Tej fiszki już nie ma – pominięto ją.')
        } else {
          setSaveError('Nie udało się zapisać odpowiedzi. Spróbuj ponownie.')
          setSaving(false)
          return
        }
      }
      setFlipped(false)
      setStep((s) => s + 1)
      setSaving(false)
    },
    [current, flipped, saving],
  )

  useEffect(() => {
    const handleKey = (event: KeyboardEvent) => {
      if (event.ctrlKey || event.metaKey || event.altKey || isTypingTarget(event.target)) return
      // Przyciski obsługują Spację/Enter same – nie dublujemy kliknięcia.
      const onButton = event.target instanceof HTMLButtonElement
      if ((event.key === ' ' || event.key === 'Enter') && !onButton && !flipped) {
        event.preventDefault()
        flip()
      } else if (event.key === '1' || event.key === 'ArrowLeft') {
        if (flipped) {
          event.preventDefault()
          void answer(false)
        }
      } else if (event.key === '2' || event.key === 'ArrowRight') {
        if (flipped) {
          event.preventDefault()
          void answer(true)
        }
      }
    }
    document.addEventListener('keydown', handleKey)
    return () => document.removeEventListener('keydown', handleKey)
  }, [flip, answer, flipped])

  return (
    <div className="h-full overflow-y-auto bg-white text-slate-900">
      <main className="mx-auto flex w-full max-w-2xl flex-col px-4 pb-16 sm:px-8">
        <header className="flex flex-wrap items-center justify-between gap-3 pt-5 pb-4">
          <div className="min-w-0">
            <p className="text-xs text-slate-500">Nauka</p>
            <h1 className="truncate text-lg font-semibold">{session?.deckName ?? deck.name}</h1>
          </div>
          <Button variant="secondary" onClick={onExit} className="min-h-11 sm:min-h-0">
            {finished ? 'Wróć do talii' : 'Zakończ'}
          </Button>
        </header>

        <p role="status" className="sr-only">
          {announcement}
        </p>

        {loadError && !session ? (
          <div className="rounded-xl border border-slate-200 p-4 text-sm text-slate-600">
            <p>{loadError}</p>
            <button type="button" onClick={() => void load()} className="mt-2 font-medium text-blue-700 hover:underline">
              Spróbuj ponownie
            </button>
          </div>
        ) : !session ? (
          <p role="status" className="text-sm text-slate-500">
            Wczytywanie…
          </p>
        ) : finished ? (
          <SessionSummary tally={tally} nextDueAt={nextDueAt} onExit={onExit} />
        ) : (
          current && (
            <>
              <div className="mb-4">
                <div className="mb-1.5 flex items-center justify-between text-xs text-slate-500">
                  <span>
                    Opanowane dziś: <span className="font-medium text-slate-700 tabular-nums">{doneCount}</span> z{' '}
                    <span className="tabular-nums">{total}</span>
                  </span>
                  <span className="tabular-nums">
                    <span className="text-emerald-700">Wiem: {tally.known}</span> ·{' '}
                    <span className="text-amber-700">Nie wiem: {tally.unknown}</span>
                  </span>
                </div>
                <ProgressBar value={doneCount} max={total} label="Postęp sesji nauki" />
              </div>

              <Flashcard key={step} card={current} flipped={flipped} onFlip={flip} buttonRef={cardRef} />

              {saveError && (
                <div className="mt-3">
                  <Alert tone="error">{saveError}</Alert>
                </div>
              )}

              <div className="mt-4">
                {flipped ? (
                  <div className="grid grid-cols-2 gap-3">
                    <button
                      type="button"
                      onClick={() => void answer(false)}
                      disabled={saving}
                      className="flex min-h-12 flex-col items-center justify-center rounded-xl border border-amber-300 bg-amber-50 px-3 py-2 font-medium text-amber-900 hover:bg-amber-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600 disabled:opacity-60"
                    >
                      Nie wiem
                      <span className="hidden text-xs font-normal text-amber-800/80 sm:block">klawisz 1 lub ←</span>
                    </button>
                    <button
                      type="button"
                      onClick={() => void answer(true)}
                      disabled={saving}
                      className="flex min-h-12 flex-col items-center justify-center rounded-xl border border-emerald-300 bg-emerald-50 px-3 py-2 font-medium text-emerald-900 hover:bg-emerald-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600 disabled:opacity-60"
                    >
                      Wiem
                      <span className="hidden text-xs font-normal text-emerald-800/80 sm:block">klawisz 2 lub →</span>
                    </button>
                  </div>
                ) : (
                  <Button onClick={flip} className="min-h-12 w-full text-base">
                    Pokaż odpowiedź
                    <span className="ml-2 hidden text-xs font-normal text-blue-100 sm:inline">Spacja</span>
                  </Button>
                )}
              </div>
            </>
          )
        )}
      </main>
    </div>
  )
}

/** „Pytanie: Co to jest X?” – kropka tylko wtedy, gdy tekst nie kończy się już znakiem interpunkcyjnym. */
function sentence(label: string, text: string): string {
  const trimmed = text.trim()
  return `${label}: ${trimmed}${/[.?!…:]$/.test(trimmed) ? '' : '.'}`
}

interface FlashcardProps {
  card: StudyCard
  flipped: boolean
  onFlip: () => void
  buttonRef: Ref<HTMLButtonElement>
}

/**
 * Fiszka z dwiema stronami w tej samej komórce siatki (wysokość = dłuższa strona), obracana w 3D.
 * Przy ograniczonym ruchu (prefers-reduced-motion) strony zmieniają się bez animacji.
 */
function Flashcard({ card, flipped, onFlip, buttonRef }: FlashcardProps) {
  return (
    <button
      ref={buttonRef}
      type="button"
      onClick={onFlip}
      aria-label={`${sentence('Pytanie', card.question)} ${flipped ? sentence('Odpowiedź', card.answer) : 'Kliknij, aby zobaczyć odpowiedź.'}`}
      className="group block w-full rounded-2xl text-left [perspective:1200px] focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-blue-600"
    >
      <div
        className={`grid transition-transform duration-500 [transform-style:preserve-3d] motion-reduce:transition-none ${
          flipped ? '[transform:rotateY(180deg)]' : ''
        }`}
      >
        <CardFace label="Pytanie" badge={card.isNew ? 'Nowa' : 'Powtórka'} hidden={flipped}>
          <p className="text-xl font-medium whitespace-pre-line text-slate-900 sm:text-2xl">{card.question}</p>
          <p className="mt-auto pt-6 text-xs text-slate-400 group-hover:text-slate-500">Kliknij fiszkę, żeby ją odwrócić</p>
        </CardFace>
        <CardFace label="Odpowiedź" hidden={!flipped} back>
          <p className="text-sm text-slate-500 whitespace-pre-line">{card.question}</p>
          <hr className="my-3 border-slate-200" />
          <p className="text-lg whitespace-pre-line text-slate-900 sm:text-xl">{card.answer}</p>
        </CardFace>
      </div>
    </button>
  )
}

function CardFace({
  label,
  badge,
  hidden,
  back = false,
  children,
}: {
  label: string
  badge?: string
  hidden: boolean
  back?: boolean
  children: ReactNode
}) {
  return (
    <div
      aria-hidden={hidden}
      className={`col-start-1 row-start-1 flex min-h-64 flex-col rounded-2xl border p-6 shadow-sm [backface-visibility:hidden] sm:min-h-72 sm:p-8 ${
        back ? 'border-blue-200 bg-blue-50/40 [transform:rotateY(180deg)]' : 'border-slate-200 bg-white'
      } ${hidden ? 'motion-reduce:invisible' : ''}`}
    >
      <div className="mb-4 flex items-center justify-between">
        <span className="text-xs font-medium tracking-wide text-slate-500 uppercase">{label}</span>
        {badge && <Badge tone={badge === 'Nowa' ? 'neutral' : 'blue'}>{badge}</Badge>}
      </div>
      {children}
    </div>
  )
}

function SessionSummary({ tally, nextDueAt, onExit }: { tally: Tally; nextDueAt: string | null; onExit: () => void }) {
  const answered = tally.known + tally.unknown

  return (
    <section aria-labelledby="study-summary-title" className="rounded-2xl border border-slate-200 p-6 text-center sm:p-8">
      <h2 id="study-summary-title" className="text-lg font-semibold text-slate-900">
        {answered === 0 ? 'Na dziś nie ma nic do nauki' : 'Koniec na dziś'}
      </h2>
      {answered > 0 && (
        <dl className="mx-auto mt-4 grid max-w-sm grid-cols-2 gap-3">
          <div className="rounded-xl bg-emerald-50 px-3 py-2">
            <dt className="text-xs text-emerald-800">Wiem</dt>
            <dd className="text-2xl font-semibold text-emerald-900 tabular-nums">{tally.known}</dd>
          </div>
          <div className="rounded-xl bg-amber-50 px-3 py-2">
            <dt className="text-xs text-amber-800">Nie wiem</dt>
            <dd className="text-2xl font-semibold text-amber-900 tabular-nums">{tally.unknown}</dd>
          </div>
        </dl>
      )}
      <p className="mt-4 text-sm text-slate-600">
        {answered > 0 && `Opanowane: ${cardsLabel(tally.known)}. `}
        {nextDueAt ? `Następna powtórka ${formatNextReview(nextDueAt)}.` : 'Kolejne powtórki pojawią się, gdy przyjdzie ich termin.'}
      </p>
      <Button onClick={onExit} className="mt-5 min-h-11 sm:min-h-0">
        Wróć do talii
      </Button>
    </section>
  )
}
