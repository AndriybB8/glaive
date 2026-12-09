import { request } from '../../lib/http'
import type { ReviewResult, StudyDeckSummary, StudySession } from './types'

/** Strefa czasowa przeglądarki – wyznacza, kiedy kończy się „dziś” w kolejce powtórek. */
function timeZone(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone
}

/** Talie użytkownika z licznikami na dziś (GET /api/flashcard-decks/study, SCRUM-126), od najnowszych. */
export function getStudyDecks(): Promise<StudyDeckSummary[]> {
  return request<StudyDeckSummary[]>(`/api/flashcard-decks/study?timeZone=${encodeURIComponent(timeZone())}`)
}

/** Kolejka nauki talii na dziś. Talia usunięta albo cudza – 404. */
export function getStudySession(deckId: string): Promise<StudySession> {
  return request<StudySession>(`/api/flashcard-decks/${deckId}/study?timeZone=${encodeURIComponent(timeZone())}`)
}

/** Zapisuje odpowiedź „wiem” / „nie wiem” i zwraca termin następnej powtórki (SM-2). Fiszka usunięta – 404. */
export function reviewFlashcard(flashcardId: string, known: boolean): Promise<ReviewResult> {
  return request<ReviewResult>(`/api/flashcards/${flashcardId}/reviews`, {
    method: 'POST',
    body: JSON.stringify({ known }),
  })
}
