import { useState } from 'react'
import { Toast } from 'radix-ui'
import { CheckCircle2, AlertCircle, AlertTriangle, Info, X } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from './button'
import { cn } from '@/lib/utils'

type FeedbackKind = 'success' | 'error' | 'warning' | 'info'
type Feedback = { id: number; message: string; kind: FeedbackKind; title?: string }

const styles = {
  success: { Icon: CheckCircle2, color: 'text-emerald-500', border: 'border-emerald-500/40' },
  error: { Icon: AlertCircle, color: 'text-destructive', border: 'border-destructive/50' },
  warning: { Icon: AlertTriangle, color: 'text-amber-500', border: 'border-amber-500/40' },
  info: { Icon: Info, color: 'text-primary', border: 'border-primary/40' },
}

/** Shared Radix toast appearance, dismissal and viewport. */
export function FeedbackToast({ feedback, onClose, duration = 5000 }: {
  feedback: Feedback | null; onClose: () => void; duration?: number
}) {
  const { t } = useTranslation()
  const style = feedback ? styles[feedback.kind] : styles.info
  return <Toast.Provider duration={duration} swipeDirection="down">
    {feedback && <Toast.Root key={feedback.id} open onOpenChange={open => { if (!open) onClose() }}
      className={cn('flex items-start gap-3 rounded-xl border bg-card p-4 text-card-foreground shadow-lg data-[swipe=move]:translate-y-[var(--radix-toast-swipe-move-y)] data-[swipe=cancel]:translate-y-0 data-[swipe=end]:translate-y-[var(--radix-toast-swipe-end-y)]', style.border)}>
      <style.Icon className={cn('size-5 shrink-0', style.color)}/>
      <div className="min-w-0 flex-1">
        {feedback.title && <Toast.Title className={cn('mb-1 text-sm font-semibold', style.color)}>{feedback.title}</Toast.Title>}
        <Toast.Description className="text-sm wrap-break-word"><bdi dir="auto">{feedback.message}</bdi></Toast.Description>
      </div>
      <Toast.Close asChild><Button type="button" variant="ghost" size="icon-sm" aria-label={t('common.close')}><X/></Button></Toast.Close>
    </Toast.Root>}
    <Toast.Viewport className="fixed inset-x-4 bottom-4 z-[100] m-0 list-none p-0 sm:start-auto sm:w-96"/>
  </Toast.Provider>
}

/** Local feedback state using the shared toast component. */
export function useFeedbackToast(duration = 5000) {
  const [feedback, setFeedback] = useState<Feedback | null>(null)
  const clear = () => setFeedback(null)
  return {
    show: (message: string, kind: FeedbackKind, title?: string) => setFeedback(previous => ({ id: (previous?.id ?? 0) + 1, message, kind, title })),
    clear,
    viewport: <FeedbackToast feedback={feedback} onClose={clear} duration={duration}/>,
  }
}
