import { useState, type KeyboardEvent } from 'react'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { IconButton } from '../../components/ui/IconButton'
import { PencilIcon, TrashIcon } from '../../components/ui/icons'
import { TextAreaField } from '../../components/ui/TextAreaField'
import { ApiError } from '../../lib/http'
import { getDeck, updateFlashcard } from './api'
import { ANSWER_MAX_LENGTH, QUESTION_MAX_LENGTH, validateDraft, type FlashcardDraft, type FlashcardDraftErrors } from './flashcardRules'
import type { Flashcard } from './types'

interface FlashcardItemProps {
  deckId: string
  card: Flashcard
  /** Numer na liście (od 1). */
  position: number
  onChanged: (card: Flashcard) => void
  /** Fiszki już nie ma na serwerze (404) – znika z listy. */
  onGone: (cardId: string) => void
  onDeleteRequest: (card: Flashcard) => void
}

/** Licznik znaków pod polem – pojawia się, gdy do limitu zostało mniej niż 10%. */
function lengthHint(value: string, max: number): string | undefined {
  const length = value.trim().length
  return length > max * 0.9 ? `${length} / ${max} znaków` : undefined
}

/** Jedna fiszka: podgląd pytania i odpowiedzi albo formularz ręcznej poprawki. */
export function FlashcardItem({ deckId, card, position, onChanged, onGone, onDeleteRequest }: FlashcardItemProps) {
  const [draft, setDraft] = useState<FlashcardDraft | null>(null)
  const [errors, setErrors] = useState<FlashcardDraftErrors>({})
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState<string | null>(null)
  /** Ktoś zmienił fiszkę w międzyczasie – pokazujemy jej aktualną treść i pytamy, co zrobić z poprawką. */
  const [conflict, setConflict] = useState(false)

  const editing = draft !== null

  const startEditing = () => {
    setDraft({ question: card.question, answer: card.answer })
    setErrors({})
    setSaveError(null)
    setConflict(false)
  }

  const cancelEditing = () => {
    setDraft(null)
    setErrors({})
    setSaveError(null)
    setConflict(false)
  }

  const save = async (version: number) => {
    if (!draft) return
    const found = validateDraft(draft)
    setErrors(found)
    if (found.question || found.answer) return

    const question = draft.question.trim()
    const answer = draft.answer.trim()
    if (question === card.question && answer === card.answer && version === card.version) {
      cancelEditing() // nic się nie zmieniło – nie ma czego zapisywać
      return
    }

    setSaving(true)
    setSaveError(null)
    try {
      const saved = await updateFlashcard(deckId, { id: card.id, question, answer, version })
      onChanged(saved)
      setDraft(null)
      setConflict(false)
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        // Serwer nie odsyła aktualnej wersji w 409 – pobieramy talię i bierzemy z niej tę fiszkę.
        try {
          const latest = (await getDeck(deckId)).flashcards.find((c) => c.id === card.id)
          if (!latest) {
            onGone(card.id)
            return
          }
          onChanged(latest)
          setConflict(true)
        } catch {
          setSaveError('Fiszka została zmieniona w innym miejscu, a nie udało się wczytać jej aktualnej treści.')
        }
      } else if (err instanceof ApiError && err.status === 404) {
        onGone(card.id)
      } else if (err instanceof ApiError && err.status === 400) {
        setSaveError(err.message)
      } else {
        setSaveError('Nie udało się zapisać fiszki. Twoja poprawka nadal jest w formularzu – spróbuj ponownie.')
      }
    } finally {
      setSaving(false)
    }
  }

  const handleKeyDown = (event: KeyboardEvent<HTMLFormElement>) => {
    if (event.key === 'Escape' && !saving) {
      event.preventDefault()
      cancelEditing()
    } else if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
      event.preventDefault()
      void save(card.version)
    }
  }

  const label = `Fiszka ${position}`

  if (editing) {
    return (
      <li className="rounded-lg border border-blue-300 bg-white p-3 shadow-sm sm:p-4">
        <form
          noValidate
          aria-label={`Edycja: ${label.toLowerCase()}`}
          onKeyDown={handleKeyDown}
          onSubmit={(event) => {
            event.preventDefault()
            void save(card.version)
          }}
          className="flex flex-col gap-3"
        >
          <p className="text-xs font-semibold text-slate-500">{label}</p>
          {conflict && (
            <Alert
              tone="warning"
              title="Ta fiszka została zmieniona w innym miejscu"
              actions={
                <>
                  <Button variant="warning" onClick={() => void save(card.version)} disabled={saving}>
                    Zapisz moją wersję
                  </Button>
                  <Button variant="warning-outline" onClick={cancelEditing} disabled={saving}>
                    Odrzuć moje zmiany
                  </Button>
                </>
              }
            >
              <p>Aktualna treść na serwerze:</p>
              <p className="mt-1">
                <span className="font-medium">P:</span> {card.question}
              </p>
              <p>
                <span className="font-medium">O:</span> {card.answer}
              </p>
            </Alert>
          )}
          <TextAreaField
            label="Pytanie"
            rows={2}
            value={draft.question}
            maxLength={QUESTION_MAX_LENGTH}
            error={errors.question}
            hint={lengthHint(draft.question, QUESTION_MAX_LENGTH)}
            disabled={saving}
            autoFocus
            onChange={(event) => setDraft({ ...draft, question: event.target.value })}
          />
          <TextAreaField
            label="Odpowiedź"
            rows={4}
            value={draft.answer}
            maxLength={ANSWER_MAX_LENGTH}
            error={errors.answer}
            hint={lengthHint(draft.answer, ANSWER_MAX_LENGTH)}
            disabled={saving}
            onChange={(event) => setDraft({ ...draft, answer: event.target.value })}
          />
          {saveError && <Alert tone="error">{saveError}</Alert>}
          {!conflict && (
            <div className="flex flex-wrap items-center justify-end gap-2">
              <span className="mr-auto hidden text-xs text-slate-500 sm:inline">Ctrl+Enter – zapisz, Esc – anuluj</span>
              <Button variant="secondary" onClick={cancelEditing} disabled={saving} className="min-h-11 sm:min-h-0">
                Anuluj
              </Button>
              <Button type="submit" disabled={saving} className="min-h-11 sm:min-h-0">
                {saving ? 'Zapisywanie…' : 'Zapisz'}
              </Button>
            </div>
          )}
        </form>
      </li>
    )
  }

  return (
    <li className="group flex gap-2 rounded-lg border border-slate-200 bg-white p-3 hover:border-slate-300 sm:p-4">
      <div className="min-w-0 flex-1">
        <p className="mb-1 text-xs font-semibold text-slate-500">{label}</p>
        <p className="text-sm font-medium break-words whitespace-pre-line text-slate-900">{card.question}</p>
        <p className="mt-2 border-t border-dashed border-slate-200 pt-2 text-sm break-words whitespace-pre-line text-slate-700">
          {card.answer}
        </p>
      </div>
      <div className="flex shrink-0 flex-col sm:flex-row sm:items-start sm:gap-0.5">
        <IconButton label={`Edytuj fiszkę ${position}`} title="Edytuj" touch onClick={startEditing}>
          <PencilIcon />
        </IconButton>
        <IconButton label={`Usuń fiszkę ${position}`} title="Usuń" tone="danger" touch onClick={() => onDeleteRequest(card)}>
          <TrashIcon />
        </IconButton>
      </div>
    </li>
  )
}
