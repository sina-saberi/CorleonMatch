import { useState } from 'react'
import { useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Map, Trophy, UsersRound, Swords, Timer, CheckCircle2 } from 'lucide-react'
import { useGetCasualMatch } from '@/api/generated/casual-matches/casual-matches'
import { useGetTournamentResults } from '@/api/generated/tournament-results/tournament-results'
import { useSession } from '@/features/auth/auth-queries'
import { MatchReprocessButton } from '@/components/organisms/match-reprocess-button'
import { useExecuteTournamentOperation, useGetTournamentAgentStatus } from '@/api/generated/tournament-operations/tournament-operations'
import { ContentState } from '@/components/organisms/content-state'
import { MatchControls } from '@/components/organisms/match-controls'
import { MatchDetailsTemplate } from '@/components/templates/match-details-template'
import { MatchDetailsHeader } from '@/components/organisms/match-details-header'
import { MatchDetailSummary } from '@/components/molecules/match-detail-summary'
import { MatchDetailsNavigation, type MatchDetailSection } from '@/components/molecules/match-details-navigation'
import { MatchConnectionCard } from '@/components/molecules/match-connection-card'
import { CasualMatchMapCard } from './casual-match-map-card'
import { MatchOverview } from '@/components/organisms/match-overview'
import { CasualMatchRoster } from './casual-match-roster'
import { CasualMatchStatistics } from './casual-match-statistics'
import { CasualMatchConfiguration } from './casual-match-configuration'
import { CasualMatchActions } from './casual-match-actions'
import { mapCatalog } from '@/constants/game-catalog'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { deathmatchKind, matchKindLabel, matchStatusLabel, matchPhaseLabel } from './casual-match-labels'

export function CasualMatchPage() {
  const { id = '' } = useParams()
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const { user } = useSession()
  const administrator = !!user?.grantedPermissions?.includes('tournaments.manage.all')
  const detail = useGetCasualMatch(id, { query: { enabled: !!id } })
  const match = detail.isError ? undefined : detail.data
  const results = useGetTournamentResults(id, { query: { enabled: !!match && !!user?.grantedPermissions?.includes('reports.view') } })
  const playable = !match?.archived && (match?.status === 'Upcoming' || match?.status === 'Ongoing')
  const agent = useGetTournamentAgentStatus(id, { query: { enabled: !!match?.canManage && playable, refetchInterval: 3000 } })
  const operation = useExecuteTournamentOperation({ mutation: {
    retry: false,
    onSettled: async () => { await Promise.all([detail.refetch(), agent.refetch()]) },
  } })
  const controls = agent.isSuccess && !agent.isRefetchError && agent.data.available ? agent.data.controls ?? null : null
  const [rosterBusy, setRosterBusy] = useState(false)
  const [lifecycleBusy, setLifecycleBusy] = useState(false)
  const [search, setSearch] = useSearchParams()
  const section = search.get('section')
  const tab: MatchDetailSection = section === 'statistics' || section === 'configuration' ? section : 'overview'


  if (detail.isPending) return <div className="flex flex-col gap-4"><ContentState page mode="loading" /></div>
  if (!match) return <div className="flex flex-col gap-4"><ContentState page mode="error" message={t('common.connectionError')} onRetry={() => void detail.refetch()} /></div>

  const number = (value: number | string | null) => value == null ? '—' : formatNumber(Number(value), language)
  const map = mapCatalog.find(item => item.id === match.map)
  const deathmatch = match.kind === deathmatchKind
  const completed = match.status === 'Completed'
  const live = match.status === 'Ongoing' && ['Prepared', 'Live', 'Paused', 'Restarting'].includes(match.phase ?? '')
  const score = !deathmatch && match.alpha != null && match.bravo != null
    ? t('operations.alpha') + ' ' + number(match.alpha) + ' : ' + number(match.bravo) + ' ' + t('operations.bravo') : null
  const winner = deathmatch || match.alpha == null || match.bravo == null ? '—'
    : t(Number(match.alpha) === Number(match.bravo) ? 'matchResults.draw' : Number(match.alpha) > Number(match.bravo) ? 'operations.alpha' : 'operations.bravo')
  const startBlocked = rosterBusy || !['Alpha', 'Bravo'].every(team => match.players.some(player => player.team === team))
  const showControls = match.canManage && playable
  const canConnect = !!match.endpoint && live

  return <MatchDetailsTemplate
    header={<MatchDetailsHeader image={map?.image} title={match.name} status={t(match.archived ? 'tournaments.archived' : matchStatusLabel(match.status))}
      actions={<>
        {administrator && <MatchReprocessButton id={match.id} standalone
          disabled={results.isError || !results.data?.analysisEnabled || !results.data.maps.some(map => !!map.analysis)}
          processing={!!results.data?.maps.some(map => map.analysisStatus === 'Pending' || map.analysisStatus === 'Processing')} />}
        <CasualMatchActions match={match} pending={operation.isPending || rosterBusy} stale={detail.isRefetchError} onBusyChange={setLifecycleBusy} />
      </>}>
      <span>{t(matchKindLabel(match.kind))}</span>
      <span className="flex items-center gap-2"><Map className="size-4 text-primary" />{map?.name ?? match.map}</span>
      <span className="flex items-center gap-2">{deathmatch ? <Timer className="size-4 text-primary" /> : <Swords className="size-4 text-primary" />}{deathmatch ? t('casualMatches.duration', { duration: number(match.deathmatchMinutes) }) : number(match.configuration.rounds) + ' ' + t('tournamentDetails.roundCount')}</span>
      {match.phase && <span className="flex items-center gap-2 tabular-nums"><Trophy className="size-4 shrink-0 text-primary" /><span>{t(matchPhaseLabel(match.phase))}{score && <> · <bdi dir="ltr">{score}</bdi></>}</span></span>}
    </MatchDetailsHeader>}
    controls={showControls && <MatchControls controls={controls} pending={operation.isPending || lifecycleBusy} standalone showStop={false}
      startBlocked={startBlocked}
      execute={action => operation.mutateAsync({ id, data: { tournamentId: id, expectedVersion: match.version, action } })}
      notice={<>
        {agent.isPending && <ContentState mode="loading" />}
        {agent.isError && <ContentState mode="error" onRetry={() => void agent.refetch()} />}
        {agent.isSuccess && !agent.data.available && <p role="status" className="mt-3 text-xs text-muted-foreground">{t('casualMatches.offline')}</p>}
        {match.phase === 'Prepared' && <p role="status" className="mt-3 text-xs text-muted-foreground">{t('casualMatches.waiting')}</p>}
      </>} />}
    connection={canConnect && <MatchConnectionCard endpoint={match.endpoint!} />}
    summary={<MatchDetailSummary items={[
      { icon: UsersRound, title: t('tournamentDetails.registered'), value: number(match.players.length) + '/' + number(match.capacity) },
      { icon: CheckCircle2, title: t(match.status === 'Upcoming' ? 'tournamentDetails.ready' : 'tournaments.matchProgress'), value: match.status === 'Upcoming' ? number(match.players.length) + '/' + number(match.capacity) : number(completed ? 1 : 0) + '/' + number(1) },
      { icon: Trophy, title: t(completed && !deathmatch ? 'tournamentDetails.winningTeam' : 'tournamentDetails.mapCount'), value: completed && !deathmatch ? winner : number(1) },
    ]} />}
    navigation={<MatchDetailsNavigation label={t('casualMatches.sections')} active={tab} onSelect={key => setSearch(previous => { const next = new URLSearchParams(previous); next.set('section', key); return next }, { replace: true })} />}>
    <div hidden={tab !== 'overview'}>
      <MatchOverview maps={<CasualMatchMapCard name={map?.name ?? match.map} image={map?.image} score={score}
        status={t(match.phase ? matchPhaseLabel(match.phase) : matchStatusLabel(match.status))} />}>
        <CasualMatchRoster match={match} disabled={operation.isPending || lifecycleBusy} onBusyChange={setRosterBusy} />
      </MatchOverview>
    </div>
    {tab === 'statistics' && <CasualMatchStatistics match={match} results={results.data} resultsPending={results.isPending} resultsError={results.isError} />}
    {tab === 'configuration' && <CasualMatchConfiguration match={match} />}
  </MatchDetailsTemplate>
}
