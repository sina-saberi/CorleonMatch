import { useEffect, useState } from 'react'
import { createPortal } from 'react-dom'
import { CheckCircle2, AlertCircle, X } from 'lucide-react'
import { Button } from './button'

type Feedback = { id: number; message: string; kind: 'success' | 'error' }

/** Temporary feedback for user-triggered actions. */
export function useFeedbackToast() {
  const [feedback, setFeedback] = useState<Feedback | null>(null)
  useEffect(() => {
    if (!feedback) return
    const timer = window.setTimeout(() => setFeedback(null), 5000)
    return () => window.clearTimeout(timer)
  }, [feedback])
  return {
    show: (message: string, kind: Feedback['kind']) => setFeedback(previous => ({ id: (previous?.id ?? 0) + 1, message, kind })),
    viewport: feedback ? createPortal(
      <div key={feedback.id} role={feedback.kind === 'error' ? 'alert' : 'status'} className="fixed end-4 top-4 z-[100] flex w-[calc(100%-2rem)] max-w-sm items-center gap-3 rounded-xl border bg-card p-3 text-card-foreground shadow-lg">
        {feedback.kind === 'success' ? <CheckCircle2 className="size-5 shrink-0 text-emerald-500"/> : <AlertCircle className="size-5 shrink-0 text-destructive"/>}
        <span className="min-w-0 flex-1 text-sm">{feedback.message}</span>
        <Button type="button" variant="ghost" size="icon" aria-label="Close" onClick={() => setFeedback(null)}><X className="size-4"/></Button>
      </div>, document.body) : null,
  }
}
