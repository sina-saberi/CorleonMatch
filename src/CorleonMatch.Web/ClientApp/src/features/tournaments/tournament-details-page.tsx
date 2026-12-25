import { ArrowLeft, CalendarDays, Map, Trophy, UsersRound, Settings2, CheckCircle2, ChartNoAxesColumn, Swords } from 'lucide-react'
import { Link, NavLink, Outlet, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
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

const tabs = [{ id: 'overview', icon: Trophy }, { id: 'teams', icon: UsersRound }, { id: 'statistics', icon: ChartNoAxesColumn }, { id: 'configuration', icon: Settings2 }] as const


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
  if (query.isPending) return <div className="flex flex-col gap-4">{back}<Card className="border p-6 ring-0" role="status">{t('common.loading')}</Card></div>
  if (!tournament || !config || !detail) return <div className="flex flex-col gap-4">{back}<Card className="border p-6 ring-0">{t(query.isError ? 'common.connectionError' : 'tournaments.notFound')}</Card></div>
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
  return <div className="flex min-w-0 flex-col gap-4">
    {back}
    <div className={showControls ? "grid min-w-0 gap-4 lg:grid-cols-2 2xl:grid-cols-4" : "min-w-0"}>
    <section className="relative isolate flex min-w-0 2xl:col-span-3 min-h-44 flex-col justify-end gap-3 overflow-hidden rounded-xl border bg-card p-4 sm:min-h-52 sm:p-6">
      <img src={tournament.image} alt="" className="absolute inset-0 -z-10 size-full object-cover" />
      <div className="absolute inset-0 -z-10 bg-linear-to-t from-background via-background/75 to-background/20" />
      <div className="mb-auto flex flex-wrap items-center justify-end gap-2">
        {user && <TournamentParticipationButton detail={detail} />}
        {administrator && <TournamentReprocessButton id={tournament.id} disabled={resultQuery.isError || !resultQuery.data?.analysisEnabled || !resultQuery.data.maps.some(map => !!map.analysis)} processing={!!resultQuery.data?.maps.some(map => map.analysisStatus === 'Pending' || map.analysisStatus === 'Processing')} />}
        <TournamentActions tournament={tournament} administrator={administrator} version={detail.tournament.version} />
      </div>
      <span className="w-fit rounded-md bg-primary px-2 py-1 text-xs font-semibold text-primary-foreground">{t(`tournaments.${tournament.status}`)}{tournament.archived && ' · ' + t('tournaments.archived')}</span>
      <h1 className="text-start text-2xl font-bold sm:text-3xl"><bdi dir="auto">{tournament.name}</bdi></h1>
      <div className="flex flex-wrap gap-x-4 gap-y-2 text-sm text-muted-foreground">
        <span className="flex items-center gap-2"><CalendarDays className="size-4 text-primary" />{formatDateTime(tournament.date, language, 'dateTime')}</span>
        <span className="flex items-center gap-2"><Map className="size-4 text-primary" />{number(config.maps.length)} {t('tournamentDetails.mapCount')}</span>
        <span className="flex items-center gap-2"><Swords className="size-4 text-primary" />{number(config.maps.length * config.rounds)} {t('tournamentDetails.roundCount')}</span>
        {detail.run && <span className="flex items-center gap-2 tabular-nums"><Trophy aria-hidden="true" className="size-4 shrink-0 text-primary" /><span>{t(operationPhaseKey(detail.run.phase))}{completed && !finalScore ? null : <> · <bdi dir="ltr">{t('operations.alpha')} {number(finalScore ? alphaTotal! : Number(detail.run.alpha))} : {number(finalScore ? bravoTotal! : Number(detail.run.bravo))} {t('operations.bravo')}</bdi></>}</span></span>}
      </div>
    </section>
    {showControls && <TournamentControls detail={detail} />}
    </div>
    {canConnect && <Card className="min-w-0 gap-2 border p-3 ring-0">
      <label htmlFor="game-server-connect" className="text-sm font-medium">{t('gameAdmission.connectCommand')}</label>
      <Input id="game-server-connect" dir="ltr" readOnly value={'connect ' + detail.serverEndpoint} onFocus={event => event.target.select()} />
      <p className="text-xs text-muted-foreground">{t('gameAdmission.connectHint')}</p>
    </Card>}
    <div className="grid grid-cols-3 gap-2 sm:gap-3">
      {[{ icon: UsersRound, title: t('tournamentDetails.registered'), value: number(tournament.players) + '/' + number(tournament.capacity) }, { icon: CheckCircle2, title: t(upcoming ? 'tournamentDetails.ready' : 'tournaments.matchProgress'), value: upcoming ? number(readyCount) + '/' + number(tournament.capacity) : detail.run ? number(tournament.completedMatches) + '/' + number(config.maps.length) : '—' }, { icon: Trophy, title: t(completed ? 'tournamentDetails.winningTeam' : 'tournamentDetails.mapCount'), value: completed ? tournament.winner ?? '—' : number(config.maps.length) }].map(({ icon: Icon, title, value }) => <Card key={title} className="min-w-0 gap-2 border p-3 ring-0"><div className="flex items-center gap-1.5 text-xs text-muted-foreground"><Icon className="size-4 shrink-0 text-primary" /><span>{title}</span></div><strong className="break-words text-lg tabular-nums sm:text-2xl">{value}</strong></Card>)}
    </div>
    <div className="grid grid-cols-4 gap-1 rounded-xl border bg-card p-1" role="group" aria-label={t('tournamentDetails.sections')}>
      {tabs.map(({ id: key, icon: Icon }) => <Button key={key} asChild variant="ghost" className="h-auto min-h-11 min-w-0 flex-col gap-1 px-0.5 py-2 text-[10px] sm:flex-row sm:gap-2 sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none aria-[current=page]:hover:bg-primary aria-[current=page]:hover:text-primary-foreground dark:aria-[current=page]:hover:bg-primary aria-[current=page]:active:translate-y-0 aria-[current=page]:cursor-default"><NavLink to={key} end><Icon className="size-4 shrink-0" /><span className="truncate">{t(`tournamentDetails.${key}`)}</span></NavLink></Button>)}
    </div>
    <Outlet context={{ tournament, config, upcoming, completed, players, readyCount, detail, results: resultQuery.data, resultsPending: resultQuery.isPending, resultsError: resultQuery.isError }} />
  </div>
}
