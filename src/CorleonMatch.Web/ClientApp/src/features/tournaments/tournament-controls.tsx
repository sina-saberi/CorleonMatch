import { LogIn, Pause, Play, RotateCcw } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { AgentTournamentDetail } from '@/api/generated/models'
import { Button } from '@/components/ui/button'
import { useTournamentOperations } from './tournament-operations'

export function TournamentControls({ detail }: { detail: AgentTournamentDetail }) {
  const { t } = useTranslation()
  const { status, mutation } = useTournamentOperations(detail)
  const controls = status.isSuccess && !status.isRefetchError && status.data.available ? status.data.controls : null
  const disabled = mutation.isPending || !controls
  const start = controls?.startAction === 'start' ? 'start' : 'warmup'
  const warmupRequired = detail.tournament.canManage && ['Upcoming', 'Prepared'].includes(detail.run?.phase ?? detail.tournament.status) &&
    (!detail.warmup.enabled || !detail.maps.length || detail.maps.some(map => !map.warmupEnabled) ||
      (detail.maps.length > 1 && !detail.warmup.beforeEveryMap))
  const secondaryClass = 'h-auto min-h-11 min-w-0 px-2 py-2 text-xs disabled:opacity-[0.42]'

  return <section aria-label={t('tournamentDetails.operations')} className="flex min-w-0 flex-col justify-center rounded-xl border bg-card p-4">
    <div className="grid grid-cols-2 gap-2">
      <Button className="col-span-2 h-11 min-w-0 disabled:opacity-50" disabled={disabled || !controls?.canStart}
        onClick={() => mutation.mutate(start)}><Play />{t(`matchResults.${start}`)}</Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canPause}
        onClick={() => mutation.mutate('pause')}><Pause /><span className="min-w-0 whitespace-normal">{t('matchResults.pause')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canResume}
        onClick={() => mutation.mutate('resume')}><Play /><span className="min-w-0 whitespace-normal">{t('matchResults.resume')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canJoin}
        onClick={() => mutation.mutate('join')}><LogIn /><span className="min-w-0 whitespace-normal">{t('matchResults.join')}</span></Button>
      <Button variant="outline" className={secondaryClass} disabled={disabled || !controls?.canRecover}
        onClick={() => mutation.mutate('recover')}><RotateCcw /><span className="min-w-0 whitespace-normal">{t('matchResults.recover')}</span></Button>
    </div>
    {warmupRequired && <p role="status" className="mt-3 text-xs text-muted-foreground">{t('matchResults.warmupRequired')}</p>}
  </section>
}
