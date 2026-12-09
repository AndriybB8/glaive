import { useState } from 'react'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Dialog } from '../../components/ui/Dialog'
import { ApiError } from '../../lib/http'

interface ConfirmDeleteDialogProps {
  title: string
  description: string
  confirmLabel: string
  errorMessage: string
  /** Usuwanie po stronie serwera. 404 traktujemy jak sukces – element zniknął już wcześniej (np. w drugiej karcie). */
  onDelete: () => Promise<void>
  onClose: () => void
  onDeleted: () => void
}

/** Potwierdzenie usunięcia talii albo pojedynczej fiszki. */
export function ConfirmDeleteDialog({ title, description, confirmLabel, errorMessage, onDelete, onClose, onDeleted }: ConfirmDeleteDialogProps) {
  const [deleting, setDeleting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const handleDelete = async () => {
    setDeleting(true)
    setError(null)
    try {
      await onDelete()
      onDeleted()
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        onDeleted()
        return
      }
      setError(errorMessage)
      setDeleting(false)
    }
  }

  return (
    <Dialog
      confirm
      title={title}
      description={description}
      onClose={onClose}
      busy={deleting}
      footer={
        <>
          {/* Fokus na „Anuluj”, żeby Enter nie usuwał przypadkiem. */}
          <Button variant="secondary" onClick={onClose} disabled={deleting} className="min-h-11 sm:min-h-0" data-autofocus>
            Anuluj
          </Button>
          <Button variant="danger" onClick={() => void handleDelete()} disabled={deleting} className="min-h-11 sm:min-h-0">
            {deleting ? 'Usuwanie…' : confirmLabel}
          </Button>
        </>
      }
    >
      {error && <Alert tone="error">{error}</Alert>}
    </Dialog>
  )
}
