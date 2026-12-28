import { ContentState } from '@/components/organisms/content-state'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { useRef } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { MatchMapOrder, type MatchMapItem } from '@/components/organisms/match-map-order'
import { useSession } from '@/features/auth/auth-queries'
import { retryMatchAnalysis } from '@/api/generated/match-analyses/match-analyses'
import { getGetTournamentResultsQueryKey } from '@/api/generated/tournament-results/tournament-results'
import type { TournamentMapResult, RetryMatchAnalysis } from '@/api/generated/models'
import { useTournamentDetails } from './tournament-details-context'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from '@/constants/game-catalog'
import { useGetTournamentReplays } from '@/api/generated/tournament-replays/tournament-replays'

export function TournamentMapOrder() {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const { tournament, config, results, resultsError, detail } = useTournamentDetails()
  const navigate = useNavigate()
  const replays = useGetTournamentReplays(tournament.id, { query: { retry: false } })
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
  const maps: MatchMapItem[] = config.maps.map((id, index) => {
    const map = results?.maps.find(item => Number(item.mapIndex) === index)
    const catalog = mapCatalog.find(item => item.id === id)
    const active = tournament.status === 'ongoing' && !!detail.run && ['Warmup','Live','Paused'].includes(detail.run.phase) && Number(detail.run.mapIndex) === index
    const canRetry = user?.grantedPermissions?.includes('tournaments.manage.all') && map?.analysisStatus === 'Failed' && !!map.analysis
    const replay = replays.data?.replays.find(replay => replay.tournamentMapId === map?.tournamentMapId)
    const score = active && detail.run ? formatScore(detail.run.alpha, detail.run.bravo) : map?.alphaScore != null && map.bravoScore != null ? formatScore(map.alphaScore, map.bravoScore) : null
    const analysis = map?.analysisStatus
    const state = !active && !results ? null : active ? t('operations.phaseLive') : analysis === 'Succeeded' || analysis === 'Processing' || analysis === 'Pending' || analysis === 'Failed' ? t(`matchResults.${analysis}`) : t(map?.completed ? 'tournaments.completed' : 'tournaments.upcoming')
    return { id: String(index), name: catalog?.name ?? id, image: catalog?.image, active, score, state,
      succeeded: analysis === 'Succeeded', actionLabel: canRetry ? t('matchResults.retry') : undefined,
      actionDisabled: !!canRetry && retry.isPending, onAction: canRetry && map ? () => retry.mutate(map) : undefined,
      onPlay: map?.completed && replay ? () => navigate(`/demo-player?tournamentId=${encodeURIComponent(tournament.id)}&captureId=${encodeURIComponent(replay.captureId)}`) : undefined }
  })
  return <MatchMapOrder maps={maps}
    help={results && !results.analysisEnabled && <StatisticExplanation label={t('states.help')} explanation={t('matchResults.analysisDisabled')} />}
    message={message && <ContentState mode="error" message={message} />} />
}
