import { ArrowLeft, Trophy, ChartNoAxesColumn, Settings2, UsersRound, Map } from 'lucide-react'
import { MatchArtwork } from '@/components/molecules/match-artwork'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { CasualMatchStatistics } from './casual-match-statistics'
import { CasualMatchConfiguration } from './casual-match-configuration'
import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useGetCasualMatch } from '@/api/generated/casual-matches/casual-matches'
import { useExecuteTournamentOperation, useGetTournamentAgentStatus } from '@/api/generated/tournament-operations/tournament-operations'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { CasualMatchRoster } from './casual-match-roster'
import { mapCatalog } from '@/constants/game-catalog'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { deathmatchKind, matchKindLabel, matchStatusLabel } from './casual-match-labels'

export function CasualMatchPage() {
  const { id = '' } = useParams()
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const detail = useGetCasualMatch(id, { query: { enabled: !!id, refetchInterval: 3000 } })
  const match = detail.data
  const playable = match?.status === 'Upcoming' || match?.status === 'Ongoing'
  const agent = useGetTournamentAgentStatus(id, {
    query: { enabled: !!match?.canManage && playable, refetchInterval: 3000 },
  })
  const [failure, setFailure] = useState('')
  const [failedStopFor, setFailedStopFor] = useState<string>()
  const operation = useExecuteTournamentOperation({ mutation: {
    onSuccess: async (receipt, request) => {
      if (!receipt.succeeded) {
        setFailure(receipt.message ?? t('casualMatches.operationError'))
        if (request.data.action === 'stop') setFailedStopFor(request.id)
      }
      await Promise.all([detail.refetch(), agent.refetch()])
    },
    onError: async (_error, request) => {
      setFailure(t('casualMatches.operationError'))
      if (request.data.action === 'stop') setFailedStopFor(request.id)
      await Promise.all([detail.refetch(), agent.refetch()])
    },
  } })
  const controls = agent.data?.controls

  const [editing, setEditing] = useState(false)
  const [search, setSearch] = useSearchParams()
  const section = search.get('section') ?? 'overview'
  const tab = ['overview', 'statistics', 'configuration'].includes(section) ? section : 'overview'

  function execute(action: string) {
    if (!match || operation.isPending) return
    if (action === 'stop' && !window.confirm(t('casualMatches.confirmStop'))) return
    if (action === 'abort' && !window.confirm(t('casualMatches.confirmAbort'))) return
    setFailure('')
    operation.mutate({ id, data: { tournamentId: id, expectedVersion: match.version, action } })
  }

  if (detail.isPending) return <ContentState page mode="loading" message={t('common.loading')} />
  if (!match) return <ContentState page mode="error" message={t('common.connectionError')} onRetry={() => void detail.refetch()} />

  function number(value: number | string | null) {
    return value == null ? '—' : formatNumber(Number(value), language)
  }

  return (
    <section className="space-y-4">
      <Button asChild variant="ghost" className="w-fit"><Link to="/matches"><ArrowLeft className="rtl:rotate-180" />{t('casualMatches.title')}</Link></Button>
      <header className="relative isolate flex min-h-52 flex-col justify-end gap-3 overflow-hidden rounded-xl border bg-card p-6">
        <MatchArtwork image={mapCatalog.find(map => map.id === match.map)?.image} />
        <span className="w-fit rounded-md bg-primary px-2 py-1 text-xs font-semibold text-primary-foreground">{t(matchStatusLabel(match.status))}</span>
        <h1 className="text-2xl font-bold sm:text-3xl"><bdi dir="auto">{match.name}</bdi></h1>
        <div className="flex flex-wrap gap-4 text-sm text-muted-foreground">
          <span>{t(matchKindLabel(match.kind))}</span>
          <span className="flex items-center gap-2"><Map className="size-4 text-primary" />{mapCatalog.find(map => map.id === match.map)?.name ?? match.map}</span>
          <span className="flex items-center gap-2"><UsersRound className="size-4 text-primary" />{number(match.players.length)} / {number(match.capacity)}</span>
          {match.deathmatchMinutes != null && <span>{t('casualMatches.duration', { duration: number(match.deathmatchMinutes) })}</span>}
        </div>
        {match.description && <p className="text-sm">{match.description}</p>}
      </header>
      {match.phase === 'Prepared' && <p role="status">{t('casualMatches.waiting')}</p>}
      {match.endpoint && <div className="max-w-sm space-y-2">
        <Label htmlFor="match-connect">{t('casualMatches.connect')}</Label>
        <Input id="match-connect" readOnly dir="ltr" value={'connect ' + match.endpoint} onFocus={event => event.target.select()} />
      </div>}
      {match.canManage && playable && (
        <div className="space-y-2">
          {agent.isPending && <ContentState mode="loading" />}
          {agent.isError && <ContentState mode="error" onRetry={() => void agent.refetch()} />}
          {agent.data && !agent.data.available && <ContentState message={t('casualMatches.offline')} />}
          <div className="flex flex-wrap gap-2">
            {controls?.canStart && match.players.length > 0 && !editing && <Button disabled={operation.isPending} onClick={() => execute('start')}>{t('casualMatches.start')}</Button>}
            {controls?.canPause && <Button variant="outline" disabled={operation.isPending} onClick={() => execute('pause')}>{t('casualMatches.pause')}</Button>}
            {controls?.canResume && <Button variant="outline" disabled={operation.isPending} onClick={() => execute('resume')}>{t('casualMatches.resume')}</Button>}
            {controls?.canRecover && <Button variant="outline" disabled={operation.isPending} onClick={() => execute('recover')}>{t('casualMatches.recover')}</Button>}
            {controls?.canFinish && <Button disabled={operation.isPending} onClick={() => execute('finish')}>{t('casualMatches.finish')}</Button>}
            {agent.data?.available && match.status === 'Ongoing' &&
              <Button variant="outline" disabled={operation.isPending} onClick={() => execute('stop')}>{t('casualMatches.stop')}</Button>}
            {match.status === 'Ongoing' && (agent.isError || agent.data?.available === false || failedStopFor === id) &&
              <Button variant="destructive" disabled={operation.isPending} onClick={() => execute('abort')}>{t('casualMatches.abort')}</Button>}
          </div>
          {failure && <p role="alert" className="text-destructive">{failure}</p>}
        </div>
      )}
      <div className="grid grid-cols-3 gap-3">{[
        { label: t('casualMatches.roster'), value: number(match.players.length) + ' / ' + number(match.capacity) },
        { label: t('casualMatches.alpha'), value: match.kind === deathmatchKind ? '—' : number(match.alpha) },
        { label: t('casualMatches.bravo'), value: match.kind === deathmatchKind ? '—' : number(match.bravo) },
      ].map(({ label, value }) => <Card key={label} className="min-w-0 gap-2 p-3"><span className="text-xs text-muted-foreground">{label}</span><strong className="text-xl tabular-nums">{value}</strong></Card>)}</div>
      <nav className="grid grid-cols-3 gap-1 rounded-xl border bg-card p-1" aria-label={t('casualMatches.sections')}>
        {([{ key: 'overview', icon: Trophy }, { key: 'statistics', icon: ChartNoAxesColumn }, { key: 'configuration', icon: Settings2 }] as const).map(({ key, icon: Icon }) => <Button key={key} variant={tab === key ? 'default' : 'ghost'} aria-current={tab === key ? 'page' : undefined} onClick={() => setSearch(previous => { const next = new URLSearchParams(previous); next.set('section', key); return next }, { replace: true })} className="h-auto min-h-11 min-w-0 flex-col gap-1 px-1 py-2 text-xs sm:flex-row sm:gap-2 sm:text-sm"><Icon className="size-4 shrink-0" /><span className="truncate">{t(`tournamentDetails.${key}`)}</span></Button>)}
      </nav>
      <div hidden={tab !== 'overview'} className="space-y-3">
        {match.status === 'Upcoming' && match.canManage ? <CasualMatchRoster key={match.version} match={match} disabled={operation.isPending} onEditing={setEditing} onSaved={async () => { await Promise.all([detail.refetch(), agent.refetch()]); setEditing(false) }} /> : <div className="grid gap-3 sm:grid-cols-2">{['Alpha', 'Bravo'].map(side => <Card key={side}><CardHeader><CardTitle>{t(side === 'Alpha' ? 'casualMatches.alpha' : 'casualMatches.bravo')}</CardTitle></CardHeader><CardContent className="space-y-2">{match.players.filter(player => player.team === side).map(player => <div key={player.userId} className="rounded-lg border p-3"><PlayerIdentity playerId={player.userId} name={player.name} /></div>)}</CardContent></Card>)}</div>}
      </div>
      {tab === 'statistics' && <CasualMatchStatistics match={match} />}
      {tab === 'configuration' && <CasualMatchConfiguration match={match} />}
    </section>
  )
}
