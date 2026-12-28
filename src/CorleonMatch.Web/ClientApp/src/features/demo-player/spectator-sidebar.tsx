import { useState } from 'react'
import { Activity, Users } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import type { OpeningDuelEvent } from '@/api/generated/models'
import type { TournamentPlayerResult } from '@/api/generated/models'

type Props = {
  mapName?: string
  tournamentName?: string
  score?: string
  alphaSide?: 'T' | 'CT'
  players?: TournamentPlayerResult[]
  events?: OpeningDuelEvent[]
}

const numeric = (value: number | string | null | undefined) => value == null ? '—' : Number(value).toLocaleString()


export function SpectatorSidebar({ mapName, tournamentName, score, alphaSide = 'T', players = [], events = [] }: Props) {
  const { t } = useTranslation()
  const [selectedPlayerId, setSelectedPlayerId] = useState<string | null>(null)
  const [activeTab, setActiveTab] = useState<'players' | 'events'>('players')


  // Team membership is stable; the replay supplies the current side assignment.
  const teams = [
    { key: 'Alpha', side: alphaSide },
    { key: 'Bravo', side: alphaSide === 'T' ? 'CT' : 'T' },
  ].map(team => ({
    ...team,
    players: players.filter(player => player.team.toLowerCase() === team.key.toLowerCase()),
  }))

  return <aside aria-label={t('demoPlayer.sidebar')} className="flex min-h-0 min-w-0 flex-col overflow-hidden rounded-xl border bg-card">
    <header className="border-b p-4">
      <p className="text-xs font-medium uppercase tracking-wider text-muted-foreground">{t('demoPlayer.matchInfo')}</p>
      <h2 className="mt-1 truncate font-semibold">{tournamentName ?? t('demoPlayer.unknownTournament')}</h2>
      <div className="mt-2 flex items-center justify-between gap-2 text-sm">
        <span className="flex items-center gap-1.5 text-muted-foreground"><span className="size-2 rounded-full bg-primary" />{mapName ?? t('demoPlayer.unknownMap')}</span>
        <span className="font-semibold tabular-nums">{score ?? '— : —'}</span>
      </div>
    </header>

    <div className="grid grid-cols-2 border-b p-1">
      <Button size="sm" variant={activeTab === 'players' ? 'secondary' : 'ghost'} onClick={() => setActiveTab('players')}><Users />{t('demoPlayer.players')}</Button>
      <Button size="sm" variant={activeTab === 'events' ? 'secondary' : 'ghost'} onClick={() => setActiveTab('events')}><Activity />{t('demoPlayer.events')}</Button>
    </div>

    {activeTab === 'players' ? <div className="min-h-0 flex-1 space-y-4 overflow-y-auto p-3">
      {teams.map(team => <section key={team.key}>
        <div className="mb-2 flex items-center justify-between">
          <h3 className="text-xs font-semibold uppercase tracking-wider">{team.side === 'T' ? team.key + ' / ' + t('demoPlayer.terrorists') : t('demoPlayer.counterTerrorists') + ' / ' + team.key}</h3>
          <span className="text-xs tabular-nums text-muted-foreground">{team.players.length}/5</span>
        </div>
        {team.players.length ? <div className="space-y-1">{team.players.map(player => <Button key={player.userId} variant={selectedPlayerId === player.userId ? 'secondary' : 'ghost'} className="h-auto w-full justify-start gap-2 px-2 py-2 text-start" onClick={() => setSelectedPlayerId(player.userId)} aria-pressed={selectedPlayerId === player.userId}>
          <span className="flex size-8 shrink-0 items-center justify-center rounded-full bg-muted text-xs font-semibold">{player.name.slice(0, 2).toUpperCase()}</span>
          <span className="min-w-0 flex-1">
            <span className="block truncate text-sm font-medium">{player.name}</span>
            <span className="block text-xs text-muted-foreground">{numeric(player.kills)} K · {numeric(player.deaths)} D · {numeric(player.assists)} A</span>
          </span>
          <span className="text-xs tabular-nums text-muted-foreground">{numeric(player.effectiveEnemyDamage)} {t('demoPlayer.damageShort')}</span>
        </Button>)}</div> : <p className="rounded-md bg-muted/40 p-3 text-xs text-muted-foreground">{t('demoPlayer.noPlayerData')}</p>}
      </section>)}
    </div> : <div className="min-h-0 flex-1 overflow-y-auto p-3">
      {events.length ? <ol className="space-y-2">{events.map((event, index) => <li key={event.tournamentMapId + ':' + event.roundSequence + ':' + event.tick + ':' + index} className="rounded-lg border p-3">
        <div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground">{t('demoPlayer.round')} {numeric(Number(event.roundNumber))}</span><span className="text-xs tabular-nums text-muted-foreground">{t('demoPlayer.tick')} {numeric(Number(event.tick))}</span></div>
        <p className="mt-1 text-sm font-medium">{event.killer.name} <span className="text-muted-foreground">→</span> {event.victim.name}</p>
        <p className="mt-1 text-xs text-muted-foreground">{event.weapon}</p>
      </li>)}</ol> : <p className="rounded-md bg-muted/40 p-3 text-xs text-muted-foreground">{t('demoPlayer.noEventData')}</p>}
    </div>}
  </aside>
}