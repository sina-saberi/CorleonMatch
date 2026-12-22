import { LogIn, Pause, Play, RotateCcw, X } from 'lucide-react'
import { Toast } from 'radix-ui'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { AgentTournamentDetail } from '@/api/generated/models'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { ApiError } from '@/lib/api'
import { useTournamentOperations } from './tournament-operations'

const failureCodes = [
  'AgentOffline', 'MultipleAgents', 'AgentBusy', 'AgentNotReady', 'TournamentChanged',
  'NotOwned', 'AnotherTournamentActive', 'RosterNotReady', 'NoActiveRun', 'OperationUnavailableInPhase',
  'TournamentUnavailable', 'OperationForbidden', 'OperationUnconfirmed',
  'OperationConnectionFailed', 'OperationStorageFailed', 'AgentOperationFailed',
] as const

export function TournamentControls({ detail }: { detail: AgentTournamentDetail }) {
  const { t } = useTranslation()
  const [resetOpen, setResetOpen] = useState(false)
  const [failure, setFailure] = useState<string | null>(null)
  const { status, mutation } = useTournamentOperations(detail)
  const controls = status.isSuccess && !status.isRefetchError && status.data.available ? status.data.controls : null
  const disabled = mutation.isPending || !controls
  const start = controls?.startAction === 'start' ? 'start' : 'warmup'
  const warmupRequired = detail.tournament.canManage && ['Upcoming', 'Prepared'].includes(detail.run?.phase ?? detail.tournament.status) &&
    (!detail.warmup.enabled || !detail.maps.length || detail.maps.some(map => !map.warmupEnabled) ||
      (detail.maps.length > 1 && !detail.warmup.beforeEveryMap))
  const secondaryClass = 'h-auto min-h-11 min-w-0 px-2 py-2 text-xs disabled:opacity-[0.42]'

  function showFailure(code?: string, message?: string | null) {
    const key = failureCodes.find(candidate => candidate === code) ?? 'AgentOperationFailed'
    setFailure(message?.trim().slice(0, 500) || t(`matchResults.${key}`))
  }

  function runOperation(action: string) {
    setFailure(null)
    mutation.mutate(action, {
      onSuccess: receipt => {
        if (!receipt.succeeded) showFailure(receipt.code, receipt.message)
      },
      onError: error => {
        if (error instanceof ApiError) {
          const fallback = error.status === 401 || error.status === 403 ? 'OperationForbidden'
            : error.status === 404 ? 'TournamentUnavailable'
            : error.status === 409 ? 'TournamentChanged'
            : 'AgentOperationFailed'
          showFailure(error.problemCode ?? fallback)
        } else {
          showFailure('OperationConnectionFailed')
        }
      },
      onSettled: () => {
        if (action === 'reset') setResetOpen(false)
      },
    })
  }

  return <section aria-label={t('tournamentDetails.operations')} className="flex min-w-0 flex-col justify-center rounded-xl border bg-card p-4">
    <div className="grid grid-cols-2 gap-2">
      <Button className="h-11 min-w-0 disabled:opacity-50" disabled={disabled || !controls?.canStart}
        onClick={() => runOperation(start)}><Play />{t(`matchResults.${start}`)}</Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canReset}
        onClick={() => setResetOpen(true)}><RotateCcw />{t('matchResults.resetMap')}</Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canPause}
        onClick={() => runOperation('pause')}><Pause /><span className="min-w-0 whitespace-normal">{t('matchResults.pause')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canResume}
        onClick={() => runOperation('resume')}><Play /><span className="min-w-0 whitespace-normal">{t('matchResults.resume')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canJoin}
        onClick={() => runOperation('join')}><LogIn /><span className="min-w-0 whitespace-normal">{t('matchResults.join')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canRecover}
        onClick={() => runOperation('recover')}><RotateCcw /><span className="min-w-0 whitespace-normal">{t('matchResults.recover')}</span></Button>
    </div>
    {warmupRequired && <p role="status" className="mt-3 text-xs text-muted-foreground">{t('matchResults.warmupRequired')}</p>}
    <Dialog open={resetOpen} onOpenChange={open => { if (!mutation.isPending) setResetOpen(open) }}>
      <DialogContent>
        <DialogHeader><DialogTitle>{t('matchResults.resetMap')}</DialogTitle><DialogDescription>{t('matchResults.resetConfirm')}</DialogDescription></DialogHeader>
        <DialogFooter>
          <Button variant="outline" disabled={mutation.isPending} onClick={() => setResetOpen(false)}>{t('common.close')}</Button>
          <Button variant="destructive" disabled={disabled || !controls?.canReset} onClick={() => runOperation('reset')}>{t('matchResults.resetMap')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
    <Toast.Provider duration={12000} swipeDirection="down" label={t('matchResults.operationFailedTitle')}>
      {failure && <Toast.Root open onOpenChange={open => { if (!open) setFailure(null) }}
        className="flex items-start gap-3 rounded-lg border border-destructive/50 bg-card p-4 text-card-foreground shadow-lg">
        <div className="min-w-0 flex-1">
          <Toast.Title className="text-sm font-semibold text-destructive">{t('matchResults.operationFailedTitle')}</Toast.Title>
          <Toast.Description className="mt-1 text-sm wrap-break-word"><bdi dir="auto">{failure}</bdi></Toast.Description>
        </div>
        <Toast.Close asChild>
          <Button variant="ghost" size="icon-sm" aria-label={t('common.close')}><X /></Button>
        </Toast.Close>
      </Toast.Root>}
      <Toast.Viewport label={t('matchResults.operationFailedTitle')} className="fixed inset-x-4 bottom-4 z-50 m-0 list-none p-0 sm:start-auto sm:w-96" />
    </Toast.Provider>
  </section>
}
