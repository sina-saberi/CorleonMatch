import { LogIn, Pause, Play, RotateCcw, X } from 'lucide-react'
import { Toast } from 'radix-ui'
import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import type { AgentOperationControls, AgentOperationReceipt } from '@/api/generated/models'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { ApiError } from '@/lib/api'

const failureCodes = [
  'AgentOffline', 'MultipleAgents', 'AgentBusy', 'AgentNotReady', 'TournamentChanged',
  'NotOwned', 'AnotherTournamentActive', 'RosterNotReady', 'NoActiveRun', 'OperationUnavailableInPhase',
  'TournamentUnavailable', 'OperationForbidden', 'OperationUnconfirmed',
  'OperationConnectionFailed', 'OperationStorageFailed', 'AgentOperationFailed',
] as const

type Props = {
  controls: AgentOperationControls | null
  pending: boolean
  execute: (action: string) => Promise<AgentOperationReceipt>
  startBlocked?: boolean
  standalone?: boolean
  showFinish?: boolean
  canStop?: boolean
  notice?: ReactNode
}

export function MatchControls({ controls, pending, execute, startBlocked = false, standalone = false, showFinish = false, canStop = false, notice }: Props) {
  const { t } = useTranslation()
  const [confirmation, setConfirmation] = useState<'reset' | 'stop' | null>(null)
  const [failure, setFailure] = useState<string | null>(null)
  const disabled = pending || !controls
  const start = standalone || controls?.startAction === 'start' ? 'start' : 'warmup'
  const secondaryClass = 'h-auto min-h-11 min-w-0 px-2 py-2 text-xs disabled:opacity-[0.42]'

  function showFailure(code?: string, message?: string | null) {
    const key = failureCodes.find(candidate => candidate === code) ?? 'AgentOperationFailed'
    setFailure(message?.trim().slice(0, 500) || t(`matchResults.${key}`))
  }

  async function runOperation(action: string) {
    if (pending || !controls) return
    setFailure(null)
    try {
      const receipt = await execute(action)
      if (!receipt.succeeded) showFailure(receipt.code, receipt.message)
    } catch (error) {
      if (error instanceof ApiError) {
        const fallback = error.status === 401 || error.status === 403 ? 'OperationForbidden'
          : error.status === 404 ? 'TournamentUnavailable'
          : error.status === 409 ? 'TournamentChanged'
          : 'AgentOperationFailed'
        showFailure(error.problemCode ?? fallback)
      } else {
        showFailure('OperationConnectionFailed')
      }
    } finally {
      setConfirmation(null)
    }
  }

  return <section aria-label={t('tournamentDetails.operations')} className="flex min-w-0 flex-col justify-center rounded-xl border bg-card p-4">
    <div className="grid grid-cols-2 gap-2">
      <Button className="h-11 min-w-0 disabled:opacity-50" disabled={disabled || !controls?.canStart || startBlocked}
        onClick={() => runOperation(start)}><Play />{t(`matchResults.${start}`)}</Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canReset}
        onClick={() => setConfirmation('reset')}><RotateCcw />{t('matchResults.resetMap')}</Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canPause}
        onClick={() => runOperation('pause')}><Pause /><span className="min-w-0 whitespace-normal">{t('matchResults.pause')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canResume}
        onClick={() => runOperation('resume')}><Play /><span className="min-w-0 whitespace-normal">{t('matchResults.resume')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canJoin}
        onClick={() => runOperation('join')}><LogIn /><span className="min-w-0 whitespace-normal">{t('matchResults.join')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canRecover}
        onClick={() => runOperation('recover')}><RotateCcw /><span className="min-w-0 whitespace-normal">{t('matchResults.recover')}</span></Button>
      {showFinish && <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canFinish}
          onClick={() => void runOperation('finish')}><span className="min-w-0 whitespace-normal">{t('casualMatches.finish')}</span></Button>}
      {standalone && <Button variant="outline" className={secondaryClass} disabled={disabled || !canStop}
          onClick={() => setConfirmation('stop')}><X /><span className="min-w-0 whitespace-normal">{t('casualMatches.stop')}</span></Button>}
    </div>
    {notice}
    <Dialog open={confirmation !== null} onOpenChange={open => { if (!pending && !open) setConfirmation(null) }}>
      <DialogContent>
        <DialogHeader><DialogTitle>{t(confirmation === 'stop' ? 'casualMatches.stop' : 'matchResults.resetMap')}</DialogTitle><DialogDescription>{t(confirmation === 'stop' ? 'casualMatches.confirmStop' : standalone ? 'casualMatches.resetConfirm' : 'matchResults.resetConfirm')}</DialogDescription></DialogHeader>
        <DialogFooter>
          <Button variant="outline" disabled={pending} onClick={() => setConfirmation(null)}>{t('common.close')}</Button>
          <Button variant="destructive" disabled={disabled || (confirmation === 'stop' ? !canStop : !controls?.canReset)} onClick={() => void runOperation(confirmation ?? 'reset')}>{t(confirmation === 'stop' ? 'casualMatches.stop' : 'matchResults.resetMap')}</Button>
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
