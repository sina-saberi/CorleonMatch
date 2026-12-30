import type { ReactNode } from 'react'
import { MatchOverview } from '@/components/organisms/match-overview'
import { Card } from '@/components/ui/card'
import { ContentState } from '@/components/organisms/content-state'
import { MatchDetailsTemplate } from '@/components/templates/match-details-template'
import { MatchDetailsHeader } from '@/components/organisms/match-details-header'
import { MatchDetailSummary } from '@/components/molecules/match-detail-summary'
import { MatchConnectionCard } from '@/components/molecules/match-connection-card'
import { MatchDetailsNavigation } from '@/components/molecules/match-details-navigation'
import { CalendarDays, Map, Trophy, UsersRound, CheckCircle2, Swords } from 'lucide-react'
import { TournamentStatisticsSkeleton } from './tournament-statistics-page'
import { NavLink, Outlet, useParams, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { useSession } from '@/features/auth/auth-queries'
import { useGetAgentTournament } from '@/api/generated/agent-tournament/agent-tournament'
import { useGetTournamentResults } from '@/api/generated/tournament-results/tournament-results'
import { detailPresentation, detailConfiguration, operationPhaseKey } from './tournament-data'

import { completeSum, metricNumber, tournamentWinner } from './tournament-result-data'
import { TournamentControls } from './tournament-controls'
import { TournamentActions } from './tournament-actions'
import { MatchReprocessButton } from '@/components/organisms/match-reprocess-button'
import { TournamentParticipationButton } from './tournament-participation-button'



function TournamentDetailsSkeleton({ back, label }: { back: ReactNode; label: string }) {
  const statistics = useLocation().pathname.endsWith('/statistics')
  return <div role="status" aria-busy="true" aria-label={label}>
    <MatchDetailsTemplate back={back}
      header={<section aria-hidden="true" className="flex min-h-44 flex-col justify-end gap-3 rounded-xl border bg-card p-4 sm:min-h-52 sm:p-6 motion-safe:animate-pulse">
        <div className="h-6 w-24 rounded bg-muted" />
        <div className="h-8 w-2/5 rounded bg-muted" />
        <div className="flex flex-wrap gap-4">{[0, 1, 2].map(i => <div key={i} className="h-5 w-28 rounded bg-muted" />)}</div>
      </section>}
      summary={<div aria-hidden="true" className="grid grid-cols-3 gap-2 sm:gap-3 motion-safe:animate-pulse">{[0, 1, 2].map(i => <Card key={i} className="min-w-0 gap-2 border p-3 ring-0"><div className="h-4 w-2/3 rounded bg-muted" /><div className="h-7 w-1/3 rounded bg-muted" /></Card>)}</div>}
      navigation={<MatchDetailsNavigation active={statistics ? "statistics" : "overview"} />}>
      {statistics ? <TournamentStatisticsSkeleton /> :
      <MatchOverview maps={<Card aria-hidden="true" className="gap-3 border p-4 ring-0 motion-safe:animate-pulse"><div className="h-5 w-36 rounded bg-muted" />{[0, 1, 2].map(i => <div key={i} className="flex items-center gap-3 rounded-lg border p-2"><div className="h-16 w-24 shrink-0 rounded bg-muted" /><div className="flex flex-1 flex-col gap-2"><div className="h-4 w-2/3 rounded bg-muted" /><div className="h-3 w-1/2 rounded bg-muted" /></div></div>)}</Card>}>
        <Card aria-hidden="true" className="gap-3 border p-4 ring-0 motion-safe:animate-pulse">
          <div className="h-5 w-40 rounded bg-muted" />
          <div className="grid gap-3 sm:grid-cols-2">{[0, 1].map(team => <div key={team} className="flex flex-col gap-2 rounded-lg border p-3"><div className="h-5 w-20 rounded bg-muted" />{Array.from({ length: 5 }, (_, i) => <div key={i} className="flex items-center gap-2 rounded-md bg-muted/30 p-2"><div className="size-8 shrink-0 rounded-full bg-muted" /><div className="h-4 w-1/2 rounded bg-muted" /><div className="ms-auto size-4 rounded bg-muted" /></div>)}</div>)}</div>
        </Card>
      </MatchOverview>}
    </MatchDetailsTemplate>
  </div>
}

export function TournamentDetailsPage() {
  const { id } = useParams()
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const query = useGetAgentTournament(id ?? '', undefined, { query: { enabled: !!id, refetchInterval: 5000 } })
  const resultQuery = useGetTournamentResults(id ?? '', { query: { enabled: !!id && !!query.data, refetchInterval: 5000 } })
  const detail = query.isError ? undefined : query.data
  const tournament = detail ? detailPresentation(detail) : undefined
  if (tournament && resultQuery.data) {
    const maps = resultQuery.data.maps
    tournament.completedMatches = maps.filter(map => map.completed).length
    tournament.mapProgressAvailable = true
    tournament.matchEvidenceAvailable = maps.some(map => map.analysisStatus === 'Succeeded')
    const winner = tournamentWinner(maps)
    if (winner) tournament.winner = t(winner === 'Draw' ? 'matchResults.draw' : winner === 'Alpha' ? 'operations.alpha' : 'operations.bravo')
  }
  const config = detail ? detailConfiguration(detail) : undefined
  const number = (value: number) => formatNumber(value, language)
  const back = null
  if (query.isPending) return <TournamentDetailsSkeleton back={back} label={t('common.loading')} />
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
        {administrator && <MatchReprocessButton id={tournament.id} disabled={resultQuery.isError || !resultQuery.data?.analysisEnabled || !resultQuery.data.maps.some(map => !!map.analysis)} processing={!!resultQuery.data?.maps.some(map => map.analysisStatus === 'Pending' || map.analysisStatus === 'Processing')} />}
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
