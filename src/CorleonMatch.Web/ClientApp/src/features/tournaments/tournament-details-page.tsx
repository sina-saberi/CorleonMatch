import { ContentState } from '@/components/organisms/content-state'
import { MatchDetailsTemplate } from '@/components/templates/match-details-template'
import { MatchDetailsHeader } from '@/components/organisms/match-details-header'
import { MatchDetailSummary } from '@/components/molecules/match-detail-summary'
import { MatchConnectionCard } from '@/components/molecules/match-connection-card'
import { MatchDetailsNavigation } from '@/components/molecules/match-details-navigation'
import { ArrowLeft, CalendarDays, Map, Trophy, UsersRound, CheckCircle2, Swords } from 'lucide-react'
import { Link, NavLink, Outlet, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { useSession } from '@/features/auth/auth-queries'
import { useGetAgentTournament } from '@/api/generated/agent-tournament/agent-tournament'
import { useGetTournamentResults } from '@/api/generated/tournament-results/tournament-results'
import { detailPresentation, detailConfiguration, operationPhaseKey } from './tournament-data'

import { completeSum, metricNumber } from './tournament-result-data'
import { TournamentControls } from './tournament-controls'
import { TournamentActions } from './tournament-actions'
import { TournamentReprocessButton } from './tournament-reprocess-button'
import { TournamentParticipationButton } from './tournament-participation-button'



export function TournamentDetailsPage() {
  const { id } = useParams()
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const query = useGetAgentTournament(id ?? '', undefined, { query: { enabled: !!id, refetchInterval: 5000 } })
  const resultQuery = useGetTournamentResults(id ?? '', { query: { enabled: !!id && !!query.data, refetchInterval: 5000 } })
  const detail = query.data
  const tournament = detail ? detailPresentation(detail) : undefined
  if (tournament && resultQuery.data) {
    const maps = resultQuery.data.maps
    tournament.completedMatches = maps.filter(map => map.completed).length
    tournament.mapProgressAvailable = true
    tournament.matchEvidenceAvailable = maps.some(map => map.analysisStatus === 'Succeeded')
    if (maps.length > 0 && maps.every(map => map.completed && map.alphaScore != null && map.bravoScore != null)) {
      const alpha = maps.filter(map => Number(map.alphaScore) > Number(map.bravoScore)).length
      const bravo = maps.filter(map => Number(map.bravoScore) > Number(map.alphaScore)).length
      tournament.winner = t(alpha === bravo ? 'matchResults.draw' : alpha > bravo ? 'operations.alpha' : 'operations.bravo')
    }
  }
  const config = detail ? detailConfiguration(detail) : undefined
  const number = (value: number) => formatNumber(value, language)
  const back = <Button asChild variant="ghost" className="w-fit"><Link to="/tournaments"><ArrowLeft className="rtl:rotate-180" />{t('tournaments.back')}</Link></Button>
  if (query.isPending) return <div className="flex flex-col gap-4">{back}<ContentState mode="loading" page /></div>
  if (!tournament || !config || !detail) return <div className="flex flex-col gap-4">{back}<ContentState mode="error" page message={t(query.isError ? 'common.connectionError' : 'tournaments.notFound')} onRetry={() => void query.refetch()} /></div>
  const upcoming = tournament.status === 'upcoming'
  const completed = tournament.status === 'completed'
  const completedMaps = resultQuery.data?.maps.filter(map => map.completed) ?? []
  const alphaTotal = completeSum(completedMaps.map(map => metricNumber(map.alphaScore)))
  const bravoTotal = completeSum(completedMaps.map(map => metricNumber(map.bravoScore)))
  const finalScore = completed && completedMaps.length === config.maps.length && alphaTotal != null && bravoTotal != null
  const administrator = !!user?.grantedPermissions?.includes('tournaments.manage.all')
  const players = detail.roster.map(player => player.displayName)
  const readyCount = Number(detail.readyCount)
  const showControls = (upcoming || tournament.status === 'ongoing') && !tournament.archived && detail.tournament.canManage
  const canConnect = !!detail.serverEndpoint && !!detail.run && ['Prepared', 'Warmup', 'Live', 'Paused'].includes(detail.run.phase) &&
    (detail.myParticipationStatus === 'Ready' || detail.tournament.canManage)
  return <MatchDetailsTemplate back={back}
    header={<MatchDetailsHeader image={tournament.image} title={tournament.name}
      status={<>{t(`tournaments.${tournament.status}`)}{tournament.archived && ' · ' + t('tournaments.archived')}</>}
      actions={<>
        {user && <TournamentParticipationButton detail={detail} />}
        {administrator && <TournamentReprocessButton id={tournament.id} disabled={resultQuery.isError || !resultQuery.data?.analysisEnabled || !resultQuery.data.maps.some(map => !!map.analysis)} processing={!!resultQuery.data?.maps.some(map => map.analysisStatus === 'Pending' || map.analysisStatus === 'Processing')} />}
        <TournamentActions tournament={tournament} administrator={administrator} version={detail.tournament.version} />
      </>}>

        <span className="flex items-center gap-2"><CalendarDays className="size-4 text-primary" />{formatDateTime(tournament.date, language, 'dateTime')}</span>
        <span className="flex items-center gap-2"><Map className="size-4 text-primary" />{number(config.maps.length)} {t('tournamentDetails.mapCount')}</span>
        <span className="flex items-center gap-2"><Swords className="size-4 text-primary" />{number(config.maps.length * config.rounds)} {t('tournamentDetails.roundCount')}</span>
        {detail.run && <span className="flex items-center gap-2 tabular-nums"><Trophy aria-hidden="true" className="size-4 shrink-0 text-primary" /><span>{t(operationPhaseKey(detail.run.phase))}{completed && !finalScore ? null : <> · <bdi dir="ltr">{t('operations.alpha')} {number(finalScore ? alphaTotal! : Number(detail.run.alpha))} : {number(finalScore ? bravoTotal! : Number(detail.run.bravo))} {t('operations.bravo')}</bdi></>}</span></span>}
    </MatchDetailsHeader>}
    controls={showControls && <TournamentControls detail={detail} />}
    connection={canConnect && <MatchConnectionCard endpoint={detail.serverEndpoint!} />}
    summary={<MatchDetailSummary items={[{ icon: UsersRound, title: t('tournamentDetails.registered'), value: number(tournament.players) + '/' + number(tournament.capacity) }, { icon: CheckCircle2, title: t(upcoming ? 'tournamentDetails.ready' : 'tournaments.matchProgress'), value: upcoming ? number(readyCount) + '/' + number(tournament.capacity) : detail.run ? number(tournament.completedMatches) + '/' + number(config.maps.length) : '—' }, { icon: Trophy, title: t(completed ? 'tournamentDetails.winningTeam' : 'tournamentDetails.mapCount'), value: completed ? tournament.winner ?? '—' : number(config.maps.length) }]} />}
    navigation={<MatchDetailsNavigation renderLink={(key, content) => <NavLink to={key} end>{content}</NavLink>} />}>
    <Outlet context={{ tournament, config, upcoming, completed, players, readyCount, detail, results: resultQuery.data, resultsPending: resultQuery.isPending, resultsError: resultQuery.isError }} />
  </MatchDetailsTemplate>
}
