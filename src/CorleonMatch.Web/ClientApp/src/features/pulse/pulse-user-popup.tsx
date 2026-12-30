import { Megaphone, Vote } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import type { PulsePreview } from './pulse-preview-store'
import { PulseSummaryView } from './pulse-summary-view'
import { summaryText } from './pulse-summary'
import { PulsePollPreview } from './pulse-poll-preview'

export function PulseUserPopup({ pulse, answerId, onAnswer, onClose, onCloseAutoFocus }: {
  pulse: PulsePreview; answerId?: string; onAnswer: (answerId: string) => void; onClose: () => void; onCloseAutoFocus: (event: Event) => void
}) {
  const { t, i18n } = useTranslation()
  const Icon = pulse.type === 'poll' ? Vote : Megaphone
  return <Dialog open onOpenChange={open => { if (!open) onClose() }}>
    <DialogContent showCloseButton={false} onCloseAutoFocus={onCloseAutoFocus} className="max-h-[85dvh] overflow-y-auto sm:max-w-xl">
      <DialogHeader>
        <div className="flex items-center gap-2 text-xs text-primary"><Icon className="size-4" aria-hidden="true" />{t('pulse.title')}<span className="text-muted-foreground">· {t(`pulse.${pulse.type}`)}</span></div>
        <DialogTitle className="text-xl leading-snug wrap-break-word"><bdi>{pulse.title}</bdi></DialogTitle>
        <DialogDescription>{formatDateTime(`${pulse.date}T${pulse.time}Z`, resolveLanguage(i18n.resolvedLanguage), 'dateTime')}</DialogDescription>
      </DialogHeader>
      {summaryText(pulse.summary).trim() && <PulseSummaryView value={pulse.summary} />}
      {pulse.type === 'poll' && <>
        <PulsePollPreview key={pulse.id} answers={pulse.answers} value={answerId ?? null} onChange={onAnswer} disabled={pulse.status !== 'live'} />
        {pulse.status === 'closed' && <p role="status" className="text-sm text-muted-foreground">{t('pulse.votingClosed')}</p>}
      </>}
      <DialogFooter><Button type="button" onClick={onClose}>{t('common.close')}</Button></DialogFooter>
    </DialogContent>
  </Dialog>
}
