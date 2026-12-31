import { Megaphone, Vote } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import type { PulseItem } from './pulse-data'
import { PulseSummaryView } from './pulse-summary-view'
import { summaryText } from './pulse-summary'
import { PulsePollPreview } from './pulse-poll-preview'
import { PulseStatusBadge } from './pulse-indicators'

export function PulseUserPopup({ pulse, answerId, onAnswer, onClose, onCloseAutoFocus, pending = false, error = false }: {
  pulse: PulseItem; answerId?: string; onAnswer: (answerId: string) => void; onClose: () => void; onCloseAutoFocus: (event: Event) => void; pending?: boolean; error?: boolean
}) {
  const { t, i18n } = useTranslation()
  const Icon = pulse.type === 'poll' ? Vote : Megaphone
  return <Dialog open onOpenChange={open => { if (!open && !pending) onClose() }}>
    <DialogContent showCloseButton={false} onCloseAutoFocus={onCloseAutoFocus} className="flex max-h-[85dvh] flex-col overflow-hidden sm:max-w-xl">
      <DialogHeader className="shrink-0">
        <div className="flex items-center justify-between gap-3">
          <div className="flex flex-wrap items-center gap-2 text-xs text-primary"><Icon className="size-4" aria-hidden="true" />{t('pulse.title')}<span className="text-muted-foreground">· {t(`pulse.${pulse.type}`)}</span></div>
          {pulse.type === 'poll' && <PulseStatusBadge status={pulse.status} />}
        </div>
        <DialogTitle className="text-xl leading-snug wrap-break-word"><bdi>{pulse.title}</bdi></DialogTitle>
        <DialogDescription>{formatDateTime(`${pulse.date}T${pulse.time}Z`, resolveLanguage(i18n.resolvedLanguage), 'dateTime')}</DialogDescription>
      </DialogHeader>
      <div className="flex min-h-0 flex-1 flex-col gap-4 overflow-y-auto overscroll-contain">
      {summaryText(pulse.summary).trim() && <PulseSummaryView value={pulse.summary} />}
      {pulse.type === 'poll' && <>
        <PulsePollPreview key={pulse.id} answers={pulse.answers} value={answerId ?? null} onChange={onAnswer} showResults={!!answerId || pulse.status === 'closed'} disabled={pending || pulse.status !== 'live' || !!answerId && !pulse.allowVoteChanges} />
        {answerId && <p role="status" className="text-xs text-muted-foreground">{t('pulse.voteSaved')}</p>}
      </>}
      {error && <p role="alert" className="text-sm text-destructive">{t('pulse.operationFailed')}</p>}
      </div>
      <DialogFooter className="shrink-0">{pulse.tournamentId && <Button asChild variant="outline"><Link to={`/tournaments/${pulse.tournamentId}`} onClick={onClose}>{t('pulse.openTournament')}</Link></Button>}<Button type="button" disabled={pending} onClick={onClose}>{t('common.close')}</Button></DialogFooter>
    </DialogContent>
  </Dialog>
}
