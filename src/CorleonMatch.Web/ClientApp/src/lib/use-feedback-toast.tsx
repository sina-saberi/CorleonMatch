import { useState } from 'react'
import { FeedbackToast, type Feedback } from '@/components/ui/feedback-toast'

/** Local feedback state using the shared toast component. */
export function useFeedbackToast(duration = 5000) {
  const [feedback, setFeedback] = useState<Feedback | null>(null)
  const clear = () => setFeedback(null)
  return {
    show: (message: string, kind: Feedback['kind'], title?: string) => setFeedback(previous => ({ id: (previous?.id ?? 0) + 1, message, kind, title })),
    clear,
    viewport: <FeedbackToast feedback={feedback} onClose={clear} duration={duration}/>,
  }
}
