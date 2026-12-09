/** Talia na ekranie wyboru nauki (FlashcardDeckStudySummaryDto) – liczniki na dziś, bez treści fiszek. */
export interface StudyDeckSummary {
  deckId: string
  name: string
  uploadedFileId: string
  totalCount: number
  /** Fiszki jeszcze bez żadnej odpowiedzi. */
  newCount: number
  /** Do powtórki dziś (w strefie użytkownika). */
  dueCount: number
  /** Najbliższy termin spośród fiszek, których dziś nie trzeba powtarzać (UTC); null – takich nie ma. */
  nextDueAt: string | null
}

/** Fiszka w kolejce nauki (StudyCardDto). */
export interface StudyCard {
  id: string
  question: string
  answer: string
  isNew: boolean
  dueAt: string | null
}

/** Sesja nauki talii na dziś (FlashcardStudyDto): najpierw powtórki, potem nowe, na końcu te z „nie wiem”. */
export interface StudySession {
  deckId: string
  deckName: string
  totalCount: number
  newCount: number
  dueCount: number
  reviewedTodayCount: number
  nextDueAt: string | null
  cards: StudyCard[]
}

/** Stan fiszki po odpowiedzi (FlashcardReviewResultDto). intervalDays = 0 – wraca jeszcze w tej sesji. */
export interface ReviewResult {
  flashcardId: string
  known: boolean
  repetitions: number
  intervalDays: number
  easeFactor: number
  dueAt: string
}
