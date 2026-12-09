/** Limity jak w Domain/Flashcards/Flashcard.cs (QuestionMaxLength, AnswerMaxLength) i FlashcardService (DailyLimit). */
export const QUESTION_MAX_LENGTH = 500
export const ANSWER_MAX_LENGTH = 1000
export const DAILY_GENERATION_LIMIT = 3

export interface FlashcardDraft {
  question: string
  answer: string
}

export interface FlashcardDraftErrors {
  question?: string
  answer?: string
}

/** Te same reguły co na serwerze: po przycięciu spacji pola nie mogą być puste ani za długie. */
export function validateDraft(draft: FlashcardDraft): FlashcardDraftErrors {
  const errors: FlashcardDraftErrors = {}
  const question = draft.question.trim()
  const answer = draft.answer.trim()
  if (question.length === 0) errors.question = 'Wpisz pytanie.'
  else if (question.length > QUESTION_MAX_LENGTH) errors.question = `Pytanie może mieć maksymalnie ${QUESTION_MAX_LENGTH} znaków.`
  if (answer.length === 0) errors.answer = 'Wpisz odpowiedź.'
  else if (answer.length > ANSWER_MAX_LENGTH) errors.answer = `Odpowiedź może mieć maksymalnie ${ANSWER_MAX_LENGTH} znaków.`
  return errors
}

/** „1 fiszka”, „3 fiszki”, „5 fiszek”, „22 fiszki”. */
export function flashcardCountLabel(count: number): string {
  const lastDigit = count % 10
  const lastTwo = count % 100
  if (count === 1) return '1 fiszka'
  if (lastDigit >= 2 && lastDigit <= 4 && (lastTwo < 12 || lastTwo > 14)) return `${count} fiszki`
  return `${count} fiszek`
}
