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
import { mapCatalog } from './tournament-catalog'
import { Progress } from '@/components/ui/progress'

export function TournamentMatchesPage() {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const { tournament, config, results, resultsPending, resultsError } = useTournamentDetails()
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
  const message = resultsError ? t('common.connectionError') : retry.isError ? t('matchResults.retryError')
    : resultsPending ? t('common.loading') : results && !results.analysisEnabled ? t('matchResults.analysisDisabled')
    : null
  return <Card className="border ring-0"><CardHeader><CardTitle>{t('tournaments.matchProgress')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3"><Progress value={tournament.completedMatches / Math.max(1, config.maps.length) * 100} />{config.maps.map((id, index) => {
    const map = results?.maps.find(item => item.name === id)
    const canRetry = user?.grantedPermissions?.includes('tournaments.manage.all') && map?.analysisStatus === 'Failed' && !!map.analysis
    const score = map?.alphaScore != null && map.bravoScore != null ? t('matchResults.score', { alpha: number(map.alphaScore), bravo: number(map.bravoScore) }) + ' · ' : ''
    const state = map ? t(`matchResults.${map.analysisStatus}` as 'matchResults.Pending') : t('tournaments.upcoming')
    const roundSummary = map?.rounds.map(round => `${number(round.sequence)}: ${round.eligible ? round.winner ?? '—' : '—'}`).join(' · ')
    const provenance = map?.analysis ? `${map.analysis.extractorVersion} / ${map.analysis.policyVersion}` : ''
    const title = [canRetry ? t('matchResults.retry') : '', t('matchResults.rounds'), roundSummary, provenance].filter(Boolean).join(' · ')
    return <div key={id} className="flex items-center justify-between gap-3 rounded-lg border p-3"><span>{number(index + 1)}. {mapCatalog.find(map => map.id === id)?.name ?? id}</span><button type="button" className="text-xs text-muted-foreground" disabled={!canRetry || retry.isPending} onClick={() => { if (map && canRetry) retry.mutate(map) }} title={title} aria-label={canRetry ? `${id}: ${t('matchResults.retry')}` : undefined}>{score}{state}</button></div>
  })}{message && <p className="text-sm text-muted-foreground" role="status">{message}</p>}</CardContent></Card>
}
