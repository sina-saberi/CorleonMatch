import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { TeamBalanceSkeleton } from '@/components/molecules/team-balance-skeleton'
import { ContentState } from '@/components/organisms/content-state'
import { useLivePlayers } from '@/realtime/live-player-state'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { GripVertical, Shuffle, LockKeyhole, X, Skull, Heart } from 'lucide-react'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { PlayerIdentity } from '@/components/molecules/player-identity'

import { useHistoricalReports } from '@/features/reports/report-queries'
import { rankPlayers } from '@/features/reports/report-data'
import { balanceTeams, ratingsForBalance } from './tournament-team-balance'
import { useSession } from '@/features/auth/auth-queries'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { cn } from '@/lib/utils'
import { useTournamentDetails } from './tournament-details-context'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { updateTournament } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetAgentTournamentQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { tournamentUpdateConfiguration } from './tournament-data'
import { TournamentBotsDialog } from './tournament-bots-dialog'
import { TournamentAddPlayersDialog } from './tournament-add-players-dialog'


import type { TournamentParticipantView } from '@/api/generated/models'

export function TournamentTeamsPage({ canRemove, removing, onRemove }: { canRemove: boolean; removing: boolean; onRemove: (player: TournamentParticipantView) => void }) {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const { tournament, detail } = useTournamentDetails()
  const snapshot = useLivePlayers(tournament.id)
  const live = detail.run?.phase === 'Live' || detail.run?.phase === 'Paused'
  const observed = live && snapshot && snapshot.runId === detail.run?.id && snapshot.mapIndex === detail.run?.mapIndex
    ? new Map(snapshot.players.map(p => [p.playerId, p.alive])) : new Map<string, boolean>()
  const teams = ['Alpha','Bravo'].map(side=>detail.roster.filter(p=>p.team===side).map(p=>p.userId))
  const cache=useQueryClient()
  const mutation=useMutation({mutationFn:(next:string[][])=>updateTournament(tournament.id,{id:tournament.id,expectedVersion:detail.tournament.version,configuration:tournamentUpdateConfiguration(detail,next[0],next[1])}),onSuccess:()=>cache.invalidateQueries({queryKey:getGetAgentTournamentQueryKey(tournament.id)})})
  const [selected, setSelected] = useState<string | null>(null)
  const [dragging, setDragging] = useState<string | null>(null)
  const [target, setTarget] = useState<string | null>(null)
  const [changed, setChanged] = useState<string[]>([])
  const administrator = !!user?.grantedPermissions?.includes('tournaments.manage.all')
  const canEdit = administrator && tournament.status === 'upcoming' && !tournament.archived
  const editable = canEdit && !mutation.isPending
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value: number) => formatNumber(value, language, { maximumFractionDigits: 2 })
  const history = useHistoricalReports()
  const playerRatings = new Map(rankPlayers(history.data ?? []).flatMap(p=>p.rating==null?[]:[[p.player.id,p.rating] as const]))
  const roster = teams.flat()
  const balance = ratingsForBalance(roster, playerRatings)
  const canBalance = history.isSuccess && roster.length > 0
  const ratings = teams.map(team=>team.reduce((sum,id)=>sum+(balance.ratings.get(id)??0),0))
  const total = ratings[0] + ratings[1]
  const share = total ? ratings[0] / total : .5

  function exchange(first: string, second: string) {
    if (!editable || first === second) return
    mutation.mutate(teams.map(team=>team.map(id=>id===first?second:id===second?first:id)))
    setChanged([first, second])
    setSelected(null)
    setDragging(null)
    setTarget(null)
  }

  function choose(name: string) {
    if (!editable) return
    if (selected && selected !== name) exchange(selected, name)
    else setSelected(selected === name ? null : name)
  }

  function autoBalance() {
    if (!editable || !canBalance) return
    mutation.mutate(balanceTeams(roster, balance.ratings))
    setChanged(teams.flat())
    setSelected(null)
    setDragging(null)
    setTarget(null)
  }

  return <div className="flex flex-col gap-3">
    <Card className="border ring-0">
      <CardHeader>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <CardTitle className="flex items-center gap-2">{t('tournamentDetails.teamBalance')}<StatisticExplanation label={t('tournamentDetails.teamBalance')} explanation={t(balance.estimated ? 'tournamentTeams.estimatedRatings' : 'tournamentTeams.instructions')} /></CardTitle>
          {canEdit && <div className="flex flex-wrap items-center gap-2">
            <TournamentBotsDialog detail={detail} disabled={!editable} />
            <TournamentAddPlayersDialog detail={detail} disabled={!editable} />
            <Button size="sm" disabled={!editable || !canBalance} onClick={autoBalance}><Shuffle />{t('tournamentTeams.autoBalance')}</Button>
          </div>}
        </div>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {mutation.isError && <ContentState mode="error" message={t('common.connectionError')} />}
        {history.isError && <ContentState mode="error" message={t('common.connectionError')} />}
        {history.isPending && history.isFetching ? <TeamBalanceSkeleton /> : <>
        <div className="flex justify-between text-sm font-semibold tabular-nums"><span className="text-sky-400">{canBalance ? number(ratings[0]) : '—'}</span><span className="text-primary">{canBalance ? number(ratings[1]) : '—'}</span></div>
        <div className="h-2 overflow-hidden rounded-full bg-muted"><svg viewBox="0 0 100 8" preserveAspectRatio="none" className="size-full"><rect width="100" height="8" fill="var(--primary)" /><rect width={share*100} height="8" fill="#60A5FA" className="transition-all duration-500" /></svg></div>
        <div className="flex justify-between text-xs text-muted-foreground"><span>{canBalance ? number(ratings[0]) : '—'}</span><span>{t(balance.estimated ? 'tournamentTeams.estimatedRatingTotal' : 'tournamentTeams.ratingTotal')}</span><span>{canBalance ? number(ratings[1]) : '—'}</span></div>
        </>}
      </CardContent>
    </Card>
    <div className="grid gap-3 sm:grid-cols-2">
      {teams.map((team, index) => <Card key={index} className="min-w-0 border ring-0">
        <CardHeader><CardTitle className={cn('flex items-center justify-between gap-2', index === 0 ? 'text-sky-400' : 'text-primary')}><span>{t('tournamentDetails.team')} <bdi dir="ltr">{index === 0 ? 'Alpha' : 'Bravo'}</bdi></span><span className="text-xs font-normal text-muted-foreground">{live ? (team.every(id => observed.has(id)) ? number(team.filter(id => observed.get(id) === true).length) + ' / ' + number(team.length) : '—') : number(team.length) + ' / ' + number(Math.ceil(tournament.capacity/2))}</span></CardTitle></CardHeader>
        <CardContent className="flex flex-col gap-2">
          {team.map(name => { const participant = detail.participants.find(p => p.userId === name); return <div key={name}
            onDragOver={event => { if (!editable || !dragging || dragging === name) return; event.preventDefault(); event.dataTransfer.dropEffect = 'move'; setTarget(name) }}
            onDragLeave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node | null)) setTarget(old => old === name ? null : old) }}
            onDrop={event => { event.preventDefault(); if (dragging) exchange(dragging, name) }}
            onDragEnd={() => { setDragging(null); setTarget(null) }}
            onAnimationEnd={() => setChanged(old => old.filter(player => player !== name))}
            className={cn('flex min-w-0 items-center gap-1 rounded-lg border bg-background/20 p-1.5 text-start text-sm transition-colors duration-200', editable && 'hover:border-primary/50', selected === name && 'border-primary bg-primary/10', target === name && 'border-primary bg-primary/15 ring-1 ring-primary/30', dragging === name && 'opacity-40', changed.includes(name) && 'animate-in fade-in duration-300 motion-reduce:animate-none')}>
            {canEdit && <Button type="button" variant="ghost" size="icon-sm" disabled={!editable} draggable={editable} aria-label={t('tournamentTeams.swapPlayer', { name })} aria-pressed={selected === name} onClick={() => choose(name)} onDragStart={event => { event.dataTransfer.setData('text/plain', name); event.dataTransfer.effectAllowed = 'move'; setDragging(name); setSelected(null) }} className="shrink-0 cursor-grab active:cursor-grabbing"><GripVertical className="size-4 text-muted-foreground" /></Button>}
            <PlayerIdentity playerId={name} name={detail.roster.find(p=>p.userId===name)?.displayName ?? name} className="flex-1" trailing={<span className="text-xs tabular-nums text-muted-foreground">{detail.roster.find(p=>p.userId===name)?.isBot ? t('operations.bot') + ' · ' : ''}{live ? (observed.has(name) ? (observed.get(name) ? <Heart className="inline size-4 text-emerald-500" aria-label={t('operations.alive', { defaultValue: 'Alive' })} /> : <Skull className="inline size-4 text-red-500" aria-label={t('operations.dead', { defaultValue: 'Dead' })} />) : null) : participant && t(participant.status === 'Ready' ? 'tournamentDetails.ready' : 'tournamentDetails.notReady')}</span>} />
            {canRemove && participant && <Button type="button" variant="ghost" size="icon-sm" className="shrink-0" disabled={removing || mutation.isPending} aria-label={t('operations.removeParticipant', { name: participant.displayName })} onClick={() => onRemove(participant)}><X /></Button>}{!canEdit && <LockKeyhole className="size-3 shrink-0 text-muted-foreground" />}
          </div> })}
        </CardContent>
      </Card>)}
    </div>
  </div>
}
