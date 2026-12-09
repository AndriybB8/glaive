import { useEffect, useState, type SubmitEvent } from 'react'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Dialog } from '../../components/ui/Dialog'
import { ApiError } from '../../lib/http'
import { formatUpdatedAt } from '../notes/formatDate'
import { getFiles } from '../files/api'
import { fileKindLabel, formatFileSize } from '../files/fileRules'
import type { UploadedFile } from '../files/types'
import { generateDeck } from './api'
import { DAILY_GENERATION_LIMIT } from './flashcardRules'
import type { FlashcardDeckWithCards } from './types'

interface GenerateDeckDialogProps {
  onClose: () => void
  onGenerated: (result: FlashcardDeckWithCards) => void
}

function describeGenerateError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 404) return 'Tego pliku już nie ma – mógł zostać usunięty. Wybierz inny.'
    if (error.status === 0 || error.status >= 500) {
      // 502 z serwera ma własny komunikat („Nie udało się wygenerować…”); 500 – np. plik bez tekstu do odczytania.
      return error.status === 502 ? error.message : 'Nie udało się wygenerować fiszek z tego pliku. Spróbuj ponownie albo wybierz inny plik.'
    }
    return error.message // 429 – dzienny limit, 400 – inne odrzucenie
  }
  return 'Nie udało się wygenerować fiszek. Sprawdź, czy backend jest uruchomiony.'
}

/** Wybór wgranego pliku i generowanie z niego talii fiszek (SCRUM-122). Po sukcesie talia od razu otwiera się do przejrzenia. */
export function GenerateDeckDialog({ onClose, onGenerated }: GenerateDeckDialogProps) {
  const [files, setFiles] = useState<UploadedFile[] | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [generating, setGenerating] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let ignore = false
    getFiles()
      .then((result) => {
        if (ignore) return
        setFiles(result)
        if (result.length > 0) setSelectedId(result[0].id)
      })
      .catch(() => {
        if (!ignore) setLoadError('Nie udało się wczytać plików.')
      })
    return () => {
      ignore = true
    }
  }, [])

  const handleSubmit = async (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!selectedId || generating) return
    setGenerating(true)
    setError(null)
    try {
      onGenerated(await generateDeck(selectedId))
    } catch (err) {
      setError(describeGenerateError(err))
      setGenerating(false)
    }
  }

  const hasFiles = files !== null && files.length > 0

  return (
    <Dialog
      title="Generuj fiszki z pliku"
      description={`Model AI przygotuje pytania i odpowiedzi na podstawie treści pliku. Limit: ${DAILY_GENERATION_LIMIT} generowania dziennie.`}
      onClose={onClose}
      onSubmit={(event) => void handleSubmit(event)}
      busy={generating}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={generating} className="min-h-11 sm:min-h-0">
            Anuluj
          </Button>
          <Button type="submit" disabled={!hasFiles || !selectedId || generating} className="min-h-11 sm:min-h-0">
            {generating ? 'Generowanie…' : 'Generuj'}
          </Button>
        </>
      }
    >
      {loadError ? (
        <Alert tone="error">{loadError}</Alert>
      ) : files === null ? (
        <p role="status" className="text-sm text-slate-500">
          Wczytywanie plików…
        </p>
      ) : files.length === 0 ? (
        <p className="text-sm text-slate-600">
          Nie masz jeszcze plików.{' '}
          <a href="#pliki" onClick={onClose} className="font-medium text-blue-700 hover:underline">
            Dodaj plik PDF, DOCX lub TXT
          </a>
          , a potem wróć tutaj.
        </p>
      ) : (
        <fieldset disabled={generating} className="min-w-0">
          <legend className="mb-1.5 text-sm font-medium text-slate-700">Plik</legend>
          <div className="max-h-64 divide-y divide-slate-200 overflow-y-auto rounded-lg border border-slate-200">
            {files.map((file, index) => (
              <label key={file.id} className="flex cursor-pointer items-center gap-3 px-3 py-2 hover:bg-slate-50 has-checked:bg-blue-50">
                <input
                  type="radio"
                  name="file"
                  value={file.id}
                  checked={selectedId === file.id}
                  onChange={() => setSelectedId(file.id)}
                  data-autofocus={index === 0 ? true : undefined}
                  className="size-4 shrink-0 accent-blue-600"
                />
                <span className="w-11 shrink-0 rounded bg-slate-100 py-0.5 text-center text-[11px] font-semibold text-slate-600">
                  {fileKindLabel(file.originalFileName)}
                </span>
                <span className="min-w-0 flex-1">
                  <span className="block truncate text-sm font-medium" title={file.originalFileName}>
                    {file.originalFileName}
                  </span>
                  <span className="block text-xs text-slate-500">
                    {formatFileSize(file.sizeBytes)} · dodano {formatUpdatedAt(file.createdAt)}
                  </span>
                </span>
              </label>
            ))}
          </div>
        </fieldset>
      )}
      {generating && (
        <p role="status" className="text-sm text-slate-600">
          Generowanie może potrwać do minuty. Nie zamykaj tej karty.
        </p>
      )}
      {error && <Alert tone="error">{error}</Alert>}
    </Dialog>
  )
}
