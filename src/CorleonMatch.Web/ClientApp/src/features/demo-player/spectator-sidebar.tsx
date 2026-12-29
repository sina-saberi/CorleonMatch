import { memo, useState } from 'react'
import { killfeedAssets } from '@/constants/assets'
import { Activity, Heart, Shield, Users } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { filterReplayEvents } from './replay-event-search'
import { ReplayWeapon } from './replay-weapon'
import { ReplayInventory } from './replay-inventory'
import type { ReplayEventRow, ReplayPlayerRow } from './replay-model'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

type Props = {
  mapName?: string
  tournamentName?: string
  score?: string
  alphaSide?: 'T' | 'CT' | null
  players?: ReplayPlayerRow[]
  events?: ReplayEventRow[]
  selectedPlayerId?: number
  onSelectPlayer?: (id: number) => void
  onSelectEvent?: (event: ReplayEventRow) => void
  onChoose?: () => void
  teamSizes?: { Alpha: number, Bravo: number }
}



export function SpectatorSidebar({ mapName, tournamentName, score, alphaSide, players = [], events = [], selectedPlayerId, onSelectPlayer, onSelectEvent, onChoose, teamSizes }: Props) {
  const { t, i18n } = useTranslation()
  const numeric = (value: number | null | undefined) => value == null ? '—' : formatNumber(value, resolveLanguage(i18n.resolvedLanguage))
  const [activeTab, setActiveTab] = useState<'players' | 'events'>('players')
  const [eventSearch, setEventSearch] = useState('')


  // Team membership is stable; the replay supplies the current side assignment.
  const teams = [
    { key: 'Alpha', side: alphaSide },
    { key: 'Bravo', side: alphaSide ? alphaSide === 'T' ? 'CT' : 'T' : null },
    ...(players.some(player => player.team === 'unknown') ? [{ key: 'unknown', side: null }] : []),
  ].map(team => ({
    ...team,
    players: players.filter(player => player.team === team.key),
  }))

  return <aside aria-label={t('demoPlayer.sidebar')} className="flex min-h-0 min-w-0 flex-col overflow-hidden rounded-xl border bg-card">
    <header className="border-b p-4">
      <p className="text-xs font-medium uppercase tracking-wider text-muted-foreground">{t('demoPlayer.matchInfo')}</p>
      <h2 className="mt-1 truncate font-semibold"><button type="button" className="max-w-full truncate text-start focus-visible:outline-primary" onClick={onChoose} aria-label={t('demoPlayer.chooseReplay')}>{tournamentName ?? t('demoPlayer.unknownTournament')}</button></h2>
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
          <h3 className="text-xs font-semibold uppercase tracking-wider">{team.key === 'unknown' ? t('demoPlayer.otherPlayers') : !team.side ? team.key : team.side === 'T' ? team.key + ' / ' + t('demoPlayer.terrorists') : t('demoPlayer.counterTerrorists') + ' / ' + team.key}</h3>
          <span className="text-xs tabular-nums text-muted-foreground">{numeric(team.players.length)}/{team.key === 'Alpha' || team.key === 'Bravo' ? numeric(teamSizes?.[team.key]) : '—'}</span>
        </div>
        {team.players.length ? <div className="space-y-1">{team.players.map(player => <Button key={player.id} variant={selectedPlayerId === player.id ? 'secondary' : 'ghost'} className="h-auto w-full flex-col items-stretch justify-start gap-1 px-2 py-2 text-start" onClick={() => onSelectPlayer?.(player.id)} aria-pressed={selectedPlayerId === player.id}>
          <span className="flex w-full items-center gap-2">
            <span className="flex size-8 shrink-0 items-center justify-center rounded-full bg-muted text-xs font-semibold">{player.name.slice(0, 2).toUpperCase()}</span>
            <span className="min-w-0 flex-1">
              <span className="block truncate text-sm font-medium">{player.name}</span>
              <span className="block text-xs text-muted-foreground">{numeric(player.kills)} {t('demoPlayer.killsShort')} · {numeric(player.deaths)} {t('demoPlayer.deathsShort')}</span>
            </span>
            <span className="flex shrink-0 items-center gap-2 text-xs tabular-nums text-muted-foreground">
              <span className="inline-flex items-center gap-1" title={t('demoPlayer.health')} aria-label={t('demoPlayer.healthValue', { value: numeric(player.health) })}>
                <Heart aria-hidden="true" className="size-3" />{numeric(player.health)}
              </span>
              <span className="inline-flex items-center gap-1" title={t('demoPlayer.armor')} aria-label={t('demoPlayer.armorValue', { value: numeric(player.armor) })}>
                <Shield aria-hidden="true" className="size-3" />{numeric(player.armor)}
              </span>
            </span>
          </span>
          <ReplayInventory items={player.inventory} activeWeapon={player.activeWeapon} />
        </Button>)}</div> : <p className="rounded-md bg-muted/40 p-3 text-xs text-muted-foreground">{t('demoPlayer.noPlayerData')}</p>}
      </section>)}
    </div> : <ReplayEventLog events={events} search={eventSearch} onSearch={setEventSearch} onSelectEvent={onSelectEvent} />}
  </aside>
}

// The log is independent of playback time and live player statistics. Keep
// its large row tree out of the HUD's frequent playback updates.
const ReplayEventLog = memo(function ReplayEventLog({ events, search, onSearch, onSelectEvent }: {
  events: ReplayEventRow[]
  search: string
  onSearch: (value: string) => void
  onSelectEvent?: (event: ReplayEventRow) => void
}) {
  const { t, i18n } = useTranslation()
  const numeric = (value: number | undefined) => value == null ? '—' : formatNumber(value, resolveLanguage(i18n.resolvedLanguage))
  const filteredEvents = filterReplayEvents(events, search, t('demoPlayer.round'), t('demoPlayer.tick'))
  return <div className="flex min-h-0 flex-1 flex-col gap-3 p-3">
      <Input type="search" value={search} onChange={event => onSearch(event.target.value)}
        aria-label={t('demoPlayer.searchEvents')} placeholder={t('demoPlayer.searchEventsPlaceholder')} className="shrink-0" />
      <div className="min-h-0 flex-1 overflow-y-auto">
      {filteredEvents.length ? <ol className="space-y-2">{filteredEvents.map(event => <li key={event.id} className="rounded-lg border p-3">
        <button type="button" onClick={() => onSelectEvent?.(event)} className="w-full text-start focus-visible:outline-primary">
        <div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground">{t('demoPlayer.round')} {numeric(event.round)}</span><span className="text-xs tabular-nums text-muted-foreground">{t('demoPlayer.tick')} {numeric(event.tick)}</span></div>
        <p className="mt-1 text-sm font-medium">{event.title}</p>
        <p className="mt-1 flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
          {event.weapon ? <ReplayWeapon weapon={event.weapon} /> : <>{event.equipment && <ReplayWeapon weapon={event.equipment} />}{event.detail}</>}
          {event.weapon && event.headshot && <img src={killfeedAssets.headshot} alt={t('demoPlayer.headshot')} title={t('demoPlayer.headshot')} className="size-4 shrink-0 object-contain brightness-0 invert" />}
        </p>
        </button>
      </li>)}</ol> : <p role="status" className="rounded-md bg-muted/40 p-3 text-xs text-muted-foreground">{t(search.trim() ? 'demoPlayer.noMatchingEvents' : 'demoPlayer.noEventData')}</p>}
      </div>
    </div>
})
