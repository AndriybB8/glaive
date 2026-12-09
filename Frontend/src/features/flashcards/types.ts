/** Talia fiszek (FlashcardDeckDto). Nazwa = nazwa pliku, z którego powstała. */
export interface FlashcardDeck {
  id: string
  name: string
  createdAt: string
  version: number
}

/** Fiszka (FlashcardDto). `version` rośnie przy każdej zmianie – serwer odrzuca zapis starszej wersji (409). */
export interface Flashcard {
  id: string
  question: string
  answer: string
  createdAt: string
  updatedAt: string
  version: number
}

/** Talia razem z fiszkami (FlashcardDeckWithCardsDto) – GET talii i wynik generowania. */
export interface FlashcardDeckWithCards {
  deck: FlashcardDeck
  flashcards: Flashcard[]
}
