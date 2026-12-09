import { request } from '../../lib/http'
import type { Flashcard, FlashcardDeck, FlashcardDeckWithCards } from './types'

const DECKS_URL = '/api/flashcard-decks'

/** Talie bieżącego użytkownika, od najnowszych (bez treści fiszek). */
export function getDecks(): Promise<FlashcardDeck[]> {
  return request<FlashcardDeck[]>(DECKS_URL)
}

/** Talia z fiszkami. Usunięta albo cudza – 404. */
export function getDeck(deckId: string): Promise<FlashcardDeckWithCards> {
  return request<FlashcardDeckWithCards>(`${DECKS_URL}/${deckId}`)
}

/**
 * Generuje nową talię z wgranego pliku (POST /api/files/{fileId}/flashcard-decks). Trwa kilka–kilkadziesiąt sekund (model AI).
 * Błędy: 429 – dzienny limit generowań, 502 – model nie odpowiedział, 404 – pliku już nie ma.
 */
export function generateDeck(fileId: string): Promise<FlashcardDeckWithCards> {
  return request<FlashcardDeckWithCards>(`/api/files/${fileId}/flashcard-decks`, { method: 'POST' })
}

/** Ręczna poprawka fiszki. `version` z ostatnio wczytanej fiszki – gdy ktoś zmienił ją w międzyczasie, serwer zwraca 409. */
export function updateFlashcard(deckId: string, card: Pick<Flashcard, 'id' | 'question' | 'answer' | 'version'>): Promise<Flashcard> {
  return request<Flashcard>(`${DECKS_URL}/${deckId}/flashcards/${card.id}`, {
    method: 'PUT',
    body: JSON.stringify({ question: card.question, answer: card.answer, version: card.version }),
  })
}

export function deleteFlashcard(deckId: string, cardId: string): Promise<void> {
  return request(`${DECKS_URL}/${deckId}/flashcards/${cardId}`, { method: 'DELETE' })
}

/** Usuwa talię razem z fiszkami i historią nauki. */
export function deleteDeck(deckId: string): Promise<void> {
  return request(`${DECKS_URL}/${deckId}`, { method: 'DELETE' })
}
