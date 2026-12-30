import { refreshSessionVisibility } from '@/features/tournaments/session-visibility'
import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Archive, ChevronDown, CircleX, LoaderCircle, Settings2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import type { CasualMatchDetail } from '@/api/generated/models'
import { useApplyTournamentAction } from '@/api/generated/tournament-administration/tournament-administration'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { ApiError } from '@/lib/api'
import { useFeedbackToast } from '@/lib/use-feedback-toast'
import { canApplyCasualMatchAction, type CasualMatchAction } from './casual-match-actions-policy'
import { refreshCasualMatch } from './casual-match-queries'

export function CasualMatchActions({ match, pending, stale, onBusyChange }: {
  match: CasualMatchDetail; pending: boolean; stale: boolean; onBusyChange: (busy: boolean) => void
}) {
  const { t, i18n } = useTranslation()
  const cache = useQueryClient()
  const navigate = useNavigate()
  const feedback = useFeedbackToast()
  const [open, setOpen] = useState(false)
  const [confirmation, setConfirmation] = useState<{ action: CasualMatchAction; version: string } | null>(null)
  const mutation = useApplyTournamentAction({ mutation: { retry: false } })
  useEffect(() => { onBusyChange(mutation.isPending) }, [mutation.isPending, onBusyChange])
  const busy = pending || mutation.isPending

  async function apply() {
    if (!confirmation || busy || stale || !canApplyCasualMatchAction(match, confirmation.action)) return
    feedback.clear()
    try {
      await mutation.mutateAsync({ id: match.id, data: { id: match.id, expectedVersion: confirmation.version, action: confirmation.action } })
      feedback.show(t(confirmation.action === 'abort' ? 'casualMatches.abortSucceeded' : 'casualMatches.archiveSucceeded'), 'success')
      setConfirmation(null)
      if (confirmation.action === 'archive') {
        navigate('/matches', { replace: true })
        await refreshSessionVisibility(cache)
        return
      }
      await refreshCasualMatch(cache, match.id)
    } catch (error) {
      feedback.show(t(error instanceof ApiError && error.status === 409 ? 'casualMatches.changed'
        : error instanceof ApiError && error.status === 403 ? 'matchResults.OperationForbidden' : 'common.connectionError'), 'error')
      if (error instanceof ApiError && error.status === 409) {
        setConfirmation(null)
        await refreshCasualMatch(cache, match.id)
      }
    }
  }

  return <>
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild><Button type="button" variant="outline" size="sm" disabled={busy || stale} aria-busy={mutation.isPending}>
        {mutation.isPending && <LoaderCircle aria-hidden="true" className="animate-spin" />}{t('tournamentActions.title')}<ChevronDown aria-hidden="true" className="size-3" />
      </Button></PopoverTrigger>
      <PopoverContent align="end" dir={i18n.dir()} className="w-64 p-1.5">
        <Button asChild variant="ghost" className="w-full justify-start" onClick={() => setOpen(false)}>
          <Link to={'/matches/' + match.id + '/edit'}><Settings2 aria-hidden="true" />{t('tournamentDetails.configuration')}</Link>
        </Button>
        {match.canManage && <>
          <div className="my-1 border-t" />
          {([{ action: 'archive', Icon: Archive }, { action: 'abort', Icon: CircleX }] as const).map(({ action, Icon }) =>
            <Button key={action} type="button" variant="ghost" disabled={busy || stale || !canApplyCasualMatchAction(match, action)}
              className={'w-full justify-start ' + (action === 'abort' ? 'text-destructive hover:text-destructive' : '')}
              onClick={() => { setOpen(false); setConfirmation({ action, version: match.version }) }}>
              <Icon aria-hidden="true" />{t(action === 'abort' ? 'casualMatches.abort' : 'casualMatches.archive')}
            </Button>)}
        </>}
      </PopoverContent>
    </Popover>
    <Dialog open={confirmation !== null} onOpenChange={next => { if (!next && !busy) setConfirmation(null) }}>
      <DialogContent showCloseButton={!busy}>
        {confirmation && <>
          <DialogHeader>
            <DialogTitle>{t(confirmation.action === 'abort' ? 'casualMatches.abort' : 'casualMatches.archive')}</DialogTitle>
            <DialogDescription>{t(confirmation.action === 'abort' ? 'casualMatches.abortConfirm' : 'casualMatches.archiveConfirm', { name: match.name })}</DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button type="button" variant="outline" disabled={busy} onClick={() => setConfirmation(null)}>{t('common.close')}</Button>
            <Button type="button" variant={confirmation.action === 'abort' ? 'destructive' : 'default'}
              disabled={busy || stale || !canApplyCasualMatchAction(match, confirmation.action)} aria-busy={mutation.isPending} onClick={() => void apply()}>
              {mutation.isPending && <LoaderCircle aria-hidden="true" className="animate-spin" />}{t(confirmation.action === 'abort' ? 'casualMatches.abort' : 'casualMatches.archive')}
            </Button>
          </DialogFooter>
        </>}
      </DialogContent>
    </Dialog>
    {feedback.viewport}
  </>
}
