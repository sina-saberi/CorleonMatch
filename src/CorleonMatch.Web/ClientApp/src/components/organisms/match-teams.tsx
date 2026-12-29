import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { GripVertical, Shuffle, LockKeyhole, X, Skull, Heart } from 'lucide-react'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { TeamBalanceSkeleton } from '@/components/molecules/team-balance-skeleton'
import { ContentState } from '@/components/organisms/content-state'
import { balanceTeams, swapPlayers, type TeamAssignments } from '@/lib/team-balance'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { cn } from '@/lib/utils'

export type MatchTeamPlayer = { id: string; name: string; isBot: boolean; ready?: boolean; removable?: boolean }
type Props = {
  players: MatchTeamPlayer[]
  teams: TeamAssignments
  capacity: number
  canEdit: boolean
  pending: boolean
  failed: boolean
  removing: boolean
  individual?: boolean
  live?: boolean
  observed?: ReadonlyMap<string, boolean>
  balance: { ratings: ReadonlyMap<string, number>; estimated: boolean; available: boolean; loading: boolean; failed: boolean }
  actions?: ReactNode
  onTeamsChange: (teams: TeamAssignments) => void
  onRemove?: (playerId: string) => void
}

export function MatchTeams({ players, teams, capacity, canEdit, pending, failed, removing, individual = false, live = false, observed = new Map(), balance, actions, onTeamsChange, onRemove }: Props) {
  const { t, i18n } = useTranslation()
  const [selected, setSelected] = useState<string | null>(null)
  const [dragging, setDragging] = useState<string | null>(null)
  const [target, setTarget] = useState<string | null>(null)
  const [changed, setChanged] = useState<string[]>([])
  const editable = canEdit && !pending && !removing
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value: number) => formatNumber(value, language, { maximumFractionDigits: 2 })
  const roster = teams.flat()
  const canBalance = balance.available && roster.length > 1
  const ratings = teams.map(team => team.reduce((sum, id) => sum + (balance.ratings.get(id) ?? 0), 0))
  const total = ratings[0] + ratings[1]
  const share = total ? ratings[0] / total : .5

  function exchange(first: string, second: string) {
    if (!editable || first === second) return
    onTeamsChange(swapPlayers(teams, first, second))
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
    onTeamsChange(balanceTeams(roster, balance.ratings))
    setChanged(teams.flat())
    setSelected(null)
    setDragging(null)
    setTarget(null)
  }

  if (individual) return <Card className="border ring-0">
    <CardHeader><div className="flex flex-wrap items-center justify-between gap-2"><CardTitle>{t('casualMatches.roster')}</CardTitle>{canEdit && <div className="flex flex-wrap gap-2">{actions}</div>}</div></CardHeader>
    <CardContent className="flex flex-col gap-3">
      {failed && <ContentState mode="error" message={t('common.connectionError')} />}
      <div className="grid gap-3 sm:grid-cols-2">{players.map(player => <div key={player.id} className="flex items-center justify-between gap-3 rounded-lg border bg-background/30 p-3">
        <PlayerIdentity playerId={player.id} name={player.name} />
        {canEdit && onRemove && <Button size="icon-sm" variant="ghost" disabled={!editable || !player.removable} aria-label={t('operations.removeParticipant', { name: player.name })} onClick={() => onRemove(player.id)}><X /></Button>}
      </div>)}</div>
    </CardContent>
  </Card>
  return <div className="flex flex-col gap-3">
    <Card className="border ring-0">
      <CardHeader>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <CardTitle className="flex items-center gap-2">{t('tournamentDetails.teamBalance')}<StatisticExplanation label={t('tournamentDetails.teamBalance')} explanation={t(balance.estimated ? 'tournamentTeams.estimatedRatings' : 'tournamentTeams.instructions')} /></CardTitle>
          {canEdit && <div className="flex flex-wrap items-center gap-2">
            {actions}
            <Button size="sm" disabled={!editable || !canBalance} onClick={autoBalance}><Shuffle />{t('tournamentTeams.autoBalance')}</Button>
          </div>}
        </div>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {failed && <ContentState mode="error" message={t('common.connectionError')} />}
        {balance.failed && <ContentState mode="error" message={t('common.connectionError')} />}
        {balance.loading ? <TeamBalanceSkeleton /> : <>
        <div className="flex justify-between text-sm font-semibold tabular-nums"><span className="text-sky-400">{canBalance ? number(ratings[0]) : '—'}</span><span className="text-primary">{canBalance ? number(ratings[1]) : '—'}</span></div>
        <div className="h-2 overflow-hidden rounded-full bg-muted"><svg viewBox="0 0 100 8" preserveAspectRatio="none" className="size-full"><rect width="100" height="8" className="fill-primary" /><rect width={share*100} height="8" className="fill-sky-400 transition-all duration-500" /></svg></div>
        <div className="flex justify-between text-xs text-muted-foreground"><span>{canBalance ? number(ratings[0]) : '—'}</span><span>{t(balance.estimated ? 'tournamentTeams.estimatedRatingTotal' : 'tournamentTeams.ratingTotal')}</span><span>{canBalance ? number(ratings[1]) : '—'}</span></div>
        </>}
      </CardContent>
    </Card>
    <div className="grid gap-3 sm:grid-cols-2">
      {teams.map((team, index) => <Card key={index} className="min-w-0 border ring-0">
        <CardHeader><CardTitle className={cn('flex items-center justify-between gap-2', index === 0 ? 'text-sky-400' : 'text-primary')}><span>{t('tournamentDetails.team')} <bdi dir="ltr">{index === 0 ? 'Alpha' : 'Bravo'}</bdi></span><span className="text-xs font-normal text-muted-foreground">{live ? (team.every(id => observed.has(id)) ? number(team.filter(id => observed.get(id) === true).length) + ' / ' + number(team.length) : '—') : number(team.length) + ' / ' + number(Math.ceil(capacity/2))}</span></CardTitle></CardHeader>
        <CardContent className="flex flex-col gap-2">
          {team.map(name => { const participant = players.find(p => p.id === name); return <div key={name}
            onDragOver={event => { if (!editable || !dragging || dragging === name) return; event.preventDefault(); event.dataTransfer.dropEffect = 'move'; setTarget(name) }}
            onDragLeave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node | null)) setTarget(old => old === name ? null : old) }}
            onDrop={event => { event.preventDefault(); if (dragging) exchange(dragging, name) }}
            onDragEnd={() => { setDragging(null); setTarget(null) }}
            onAnimationEnd={() => setChanged(old => old.filter(player => player !== name))}
            className={cn('flex min-w-0 items-center gap-1 rounded-lg border bg-background/20 p-1.5 text-start text-sm transition-colors duration-200', editable && 'hover:border-primary/50', selected === name && 'border-primary bg-primary/10', target === name && 'border-primary bg-primary/15 ring-1 ring-primary/30', dragging === name && 'opacity-40', changed.includes(name) && 'animate-in fade-in duration-300 motion-reduce:animate-none')}>
            {canEdit && <Button type="button" variant="ghost" size="icon-sm" disabled={!editable} draggable={editable} aria-label={t('tournamentTeams.swapPlayer', { name: participant?.name ?? name })} aria-pressed={selected === name} onClick={() => choose(name)} onDragStart={event => { event.dataTransfer.setData('text/plain', name); event.dataTransfer.effectAllowed = 'move'; setDragging(name); setSelected(null) }} className="shrink-0 cursor-grab active:cursor-grabbing"><GripVertical className="size-4 text-muted-foreground" /></Button>}
            <PlayerIdentity playerId={name} name={participant?.name ?? name} className="flex-1" trailing={<span className="text-xs tabular-nums text-muted-foreground">{participant?.isBot ? t('operations.bot') + ' · ' : ''}{live ? (observed.has(name) ? (observed.get(name) ? <Heart className="inline size-4 text-emerald-500" aria-label={t('operations.alive', { defaultValue: 'Alive' })} /> : <Skull className="inline size-4 text-red-500" aria-label={t('operations.dead', { defaultValue: 'Dead' })} />) : null) : participant?.ready != null && t(participant.ready ? 'tournamentDetails.ready' : 'tournamentDetails.notReady')}</span>} />
            {onRemove && participant && <Button type="button" variant="ghost" size="icon-sm" className="shrink-0" disabled={removing || pending || participant.removable === false} aria-label={t('operations.removeParticipant', { name: participant.name })} onClick={() => onRemove(participant.id)}><X /></Button>}{!canEdit && <LockKeyhole className="size-3 shrink-0 text-muted-foreground" />}
          </div> })}
        </CardContent>
      </Card>)}
    </div>
  </div>
}
