import { ContentState } from '@/components/organisms/content-state'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { useSession } from '@/features/auth/auth-queries'
import { retryMatchAnalysis } from '@/api/generated/match-analyses/match-analyses'
import { getGetTournamentResultsQueryKey } from '@/api/generated/tournament-results/tournament-results'
import type { TournamentMapResult, RetryMatchAnalysis } from '@/api/generated/models'
import { useTournamentDetails } from './tournament-details-context'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from '@/constants/game-catalog'
import { Map as MapIcon } from 'lucide-react'

export function TournamentMapOrder() {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const { tournament, config, results, resultsError, detail } = useTournamentDetails()
  const cache = useQueryClient()
  const requests = useRef(new Map<string, RetryMatchAnalysis>())
  const retry = useMutation({
    retry: false,
    mutationFn: async (map: TournamentMapResult) => {
      if (!map.analysis || !map.mapMatchId) return
      let request = requests.current.get(map.analysis.id)
      if (!request) {
        request = { mapMatchId: map.mapMatchId, revisionId: map.analysis.id, expectedVersion: map.analysis.version, requestId: crypto.randomUUID() }
        requests.current.set(map.analysis.id, request)
      }
      return retryMatchAnalysis(map.mapMatchId, map.analysis.id, request)
    },
    onSettled: () => cache.invalidateQueries({ queryKey: getGetTournamentResultsQueryKey(tournament.id) }),
  })
  const number = (value: number | string) => formatNumber(Number(value), resolveLanguage(i18n.resolvedLanguage))
  const formatScore = (alpha: number | string, bravo: number | string) => t('operations.alpha') + ' ' + number(alpha) + ' : ' + number(bravo) + ' ' + t('operations.bravo')
  const message = resultsError ? t('common.connectionError') : retry.isError ? t('matchResults.retryError')
    : null
  return <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><MapIcon className="size-4 text-primary" />{t('tournaments.maps')}{results && !results.analysisEnabled && <StatisticExplanation label={t('states.help')} explanation={t('matchResults.analysisDisabled')} />}</CardTitle></CardHeader><CardContent className="flex flex-col gap-2">{config.maps.map((id, index) => {
    const map = results?.maps.find(item => Number(item.mapIndex) === index)
    const catalog = mapCatalog.find(item => item.id === id)
    const active = tournament.status === 'ongoing' && !!detail.run && ['Warmup','Live','Paused'].includes(detail.run.phase) && Number(detail.run.mapIndex) === index
    const canRetry = user?.grantedPermissions?.includes('tournaments.manage.all') && map?.analysisStatus === 'Failed' && !!map.analysis
    const score = active && detail.run ? formatScore(detail.run.alpha, detail.run.bravo) : map?.alphaScore != null && map.bravoScore != null ? formatScore(map.alphaScore, map.bravoScore) : null
    const analysis = map?.analysisStatus
    const state = !active && !results ? null : active ? t('operations.phaseLive') : analysis === 'Succeeded' || analysis === 'Processing' || analysis === 'Pending' || analysis === 'Failed' ? t(`matchResults.${analysis}`) : t(map?.completed ? 'tournaments.completed' : 'tournaments.upcoming')
    return <div key={index} className={'flex items-center gap-3 rounded-lg border p-2 ' + (active ? 'border-primary bg-primary/10' : 'bg-background/30')}>
      <span className="w-5 text-center font-semibold text-primary">{number(index + 1)}</span>
      {catalog?.image ? <img src={catalog.image} alt="" className="h-12 w-20 shrink-0 rounded object-cover" /> : <div className="grid h-12 w-20 shrink-0 place-items-center rounded bg-muted"><MapIcon className="size-5 text-muted-foreground" /></div>}
      <div className="min-w-0 flex-1"><p className="font-medium">{catalog?.name ?? id}</p>{score && <p className="text-xs font-medium tabular-nums">{score}</p>}</div>
      {state && <button type="button" disabled={!canRetry || retry.isPending} onClick={() => { if (map && canRetry) retry.mutate(map) }} title={canRetry ? t('matchResults.retry') : undefined} className={'shrink-0 rounded-md px-2 py-1 text-xs font-medium ' + (active ? 'bg-primary text-primary-foreground' : analysis === 'Succeeded' ? 'bg-emerald-500/15 text-emerald-400' : 'bg-muted text-muted-foreground')}>{state}</button>}
    </div>
  })}{message && <ContentState mode="error" message={message} />}</CardContent></Card>
}
