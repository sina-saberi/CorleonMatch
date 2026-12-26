import { lazy, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { TournamentResults } from '@/api/generated/models'
import { useGetTournamentMapHeatmap, useGetTournamentOpeningDuels } from '@/api/generated/tournament-results/tournament-results'
import { TacticalMap } from '@/components/organisms/tactical-map'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { StickyReportFilters } from '@/components/organisms/sticky-report-filters'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { tacticalMaps } from '@/constants/tactical-maps'
import { worldToMapLatLng, type TacticalMapDataState } from '@/lib/tactical-map'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { openingDuelKey, openingDuelPoint } from './opening-duel-data'
import { mapHeatmapPoint } from '@/lib/map-heatmap'
import { mapCatalog, weaponCatalog } from './tournament-catalog'

const OpeningDuelLayer = lazy(() => import('./opening-duel-layer').then(module => ({ default: module.OpeningDuelLayer })))
const MapHeatmapLayer = lazy(() => import('@/components/organisms/map-heatmap-layer').then(module => ({ default: module.MapHeatmapLayer })))

export function TournamentOpeningDuels({ results }: { results: TournamentResults }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const n = (value: number | string) => formatNumber(Number(value), language, { maximumFractionDigits: 1 })
  const scopeRef = useRef<HTMLDivElement>(null)
  const [filters, setFilters] = useState({ map: '', team: 'all', player: 'all', side: 'all', role: 'Killer' })
  const [selection, setSelection] = useState('')
  const [view, setView] = useState('duels')
  const [heatMode, setHeatMode] = useState('Kills')
  const heatmap = view === 'heatmap'
  const map = results.maps.find(m => m.tournamentMapId === filters.map) ?? results.maps[0]
  const optional = (value: string) => value === 'all' ? undefined : value
  const params = { mapId: map?.tournamentMapId, team: optional(filters.team), player: optional(filters.player), side: optional(filters.side), role: filters.role }
  const revisions = results.maps.map(m => m.analysis?.id ?? m.analysisStatus)
  const query = useGetTournamentOpeningDuels(results.tournamentId, params, {
    query: { enabled: !!map && !heatmap, queryKey: ['tournament-opening-duels', results.tournamentId, params, revisions], staleTime: 30_000 },
  })
  const heatParams = { mapId: map?.tournamentMapId, team: optional(filters.team), player: optional(filters.player), side: optional(filters.side), mode: heatMode }
  const heatQuery = useGetTournamentMapHeatmap(results.tournamentId, heatParams, {
    query: { enabled: !!map && heatmap, queryKey: ['tournament-map-heatmap', results.tournamentId, heatParams, revisions], staleTime: 30_000 },
  })
  const activeQuery = heatmap ? heatQuery : query
  const data = query.data
  const events = data?.events ?? []
  const metadata = map ? tacticalMaps[map.name] : undefined
  const plotted = events.filter(e => metadata && e.killerPosition && e.victimPosition &&
    worldToMapLatLng(metadata, openingDuelPoint(e.killerPosition)) && worldToMapLatLng(metadata, openingDuelPoint(e.victimPosition)))
  const selected = events.find(e => openingDuelKey(e) === selection) ?? plotted[0] ?? events[0]
  const duelState: TacticalMapDataState = query.isPending ? 'loading' : data?.eventStatus !== 'Complete' ? 'unavailable'
    : events.length === 0 ? 'empty' : plotted.length === 0 ? 'unavailable' : 'ready'
  const heatCells = heatQuery.data?.cells ?? []
  const missingHeatEvents = heatCells.filter(c => !metadata || !worldToMapLatLng(metadata, mapHeatmapPoint(c, heatQuery.data?.cellSize ?? 128)))
    .reduce((sum, cell) => sum + Number(cell.count), 0)
  const heatState: TacticalMapDataState = heatQuery.isPending ? 'loading' : heatQuery.data?.status !== 'Complete' ? 'unavailable'
    : heatCells.length === 0 ? 'empty' : missingHeatEvents === Number(heatQuery.data.matchingEvents) ? 'unavailable' : 'ready'
  const players = map?.players.filter(p => filters.team === 'all' || p.team === filters.team) ?? []
  const field = (key: keyof typeof filters, label: string, value: string, options: { value: string; label: string }[]) => <div className="flex min-w-0 flex-col gap-2">
    <Label htmlFor={`opening-filter-${key}`}>{label}</Label>
    <Select value={value} dir={i18n.dir()} onValueChange={v => { setFilters(old => ({ ...old, [key]: v, ...(key === 'map' || key === 'team' ? { player: 'all' } : {}) })); setSelection('') }}>
      <SelectTrigger id={`opening-filter-${key}`} className="w-full bg-background dark:bg-background"><SelectValue/></SelectTrigger>
      <SelectContent><SelectGroup>{options.map(o => <SelectItem key={o.value} value={o.value}>{o.label}</SelectItem>)}</SelectGroup></SelectContent>
    </Select>
  </div>
  const side = (value: string) => t(value === 'CT' ? 'tacticalMap.CT' : 'tacticalMap.T')
  const team = (value: string) => t(value === 'Alpha' ? 'operations.alpha' : 'operations.bravo')
  return <Tabs value={view} onValueChange={setView} dir={i18n.dir()}><Card ref={scopeRef} className="min-w-0 border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-1">{t('tacticalMap.title')}<StatisticExplanation label={t('statisticsPage.helpLabel', { statistic: t('tacticalMap.title') })} explanation={t(heatmap ? 'tacticalMap.heatExplanation' : 'tacticalMap.explanation')}/></CardTitle></CardHeader>
    <CardContent className="flex min-w-0 flex-col gap-4 lg:flex-row lg:items-start">
      <div className="min-w-0 flex-1">
        {activeQuery.isError ? <div role="alert" className="flex flex-wrap items-center gap-3 text-sm text-destructive"><p>{t(heatmap ? 'tacticalMap.heatFailed' : 'tacticalMap.failed')}</p><Button variant="outline" onClick={() => void activeQuery.refetch()}>{t('tacticalMap.retry')}</Button></div>
          : <TacticalMap mapId={map?.name} state={heatmap ? heatState : duelState} emptyMessage={heatmap ? t('tacticalMap.heatEmpty') : undefined}>{context => heatmap
            ? heatQuery.data && <MapHeatmapLayer context={context} report={heatQuery.data}/>
            : <OpeningDuelLayer context={context} events={plotted} selected={selected ? openingDuelKey(selected) : ''} onSelect={setSelection}/>}</TacticalMap>}
      </div>
      <div className="flex min-w-0 flex-1 flex-col gap-4">
        <TabsList aria-label={t('tacticalMap.view')} className="w-full">
          <TabsTrigger value="duels" className="data-active:border-primary data-active:bg-primary data-active:text-primary-foreground dark:data-active:border-primary dark:data-active:bg-primary dark:data-active:text-primary-foreground data-active:hover:text-primary-foreground dark:data-active:hover:text-primary-foreground">{t('tacticalMap.openingDuels')}</TabsTrigger>
          <TabsTrigger value="heatmap" className="data-active:border-primary data-active:bg-primary data-active:text-primary-foreground dark:data-active:border-primary dark:data-active:bg-primary dark:data-active:text-primary-foreground data-active:hover:text-primary-foreground dark:data-active:hover:text-primary-foreground">{t('tacticalMap.heatmap')}</TabsTrigger>
        </TabsList>
        <TabsContent value={view} className="flex min-w-0 flex-col gap-4">
          <StickyReportFilters id="opening-duel-filters" label={t('reports.filters')} scopeRef={scopeRef} embedded sticky={false}>
            <div className="grid grid-cols-2 gap-3">
              {field('map', t('reports.map'), map?.tournamentMapId ?? '', results.maps.map(m => ({ value: m.tournamentMapId, label: mapCatalog.find(c => c.id === m.name)?.name ?? m.name })))}
              {heatmap ? <div className="flex min-w-0 flex-col gap-2">
                <Label htmlFor="heatmap-mode">{t('tacticalMap.role')}</Label>
                <Select value={heatMode} dir={i18n.dir()} onValueChange={setHeatMode}>
                  <SelectTrigger id="heatmap-mode" className="w-full bg-background dark:bg-background"><SelectValue/></SelectTrigger>
                  <SelectContent><SelectGroup>{['Kills', 'Deaths'].map(value => <SelectItem key={value} value={value}>{t(value === 'Kills' ? 'tacticalMap.kills' : 'tacticalMap.deaths')}</SelectItem>)}</SelectGroup></SelectContent>
                </Select>
              </div> : field('role', t('tacticalMap.role'), filters.role, ['Killer', 'Victim'].map(value => ({ value, label: t(value === 'Killer' ? 'tacticalMap.Killer' : 'tacticalMap.Victim') })))}
              {field('team', t('tournamentDetails.team'), filters.team, [{ value: 'all', label: t('tacticalMap.allTeams') }, ...['Alpha', 'Bravo'].map(value => ({ value, label: team(value) }))])}
              {field('player', t('tournamentStats.player'), filters.player, [{ value: 'all', label: t('tacticalMap.allPlayers') }, ...players.map(p => ({ value: p.userId, label: p.name }))])}
              {field('side', t('tacticalMap.side'), filters.side, [{ value: 'all', label: t('tacticalMap.allSides') }, ...['CT', 'T'].map(value => ({ value, label: side(value) }))])}
            </div>
          </StickyReportFilters>
          {heatmap && heatQuery.data?.status === 'Complete' && <p role="status" className="text-sm tabular-nums text-muted-foreground">{t('tacticalMap.heatSummary', { count: n(heatQuery.data.matchingEvents ?? 0) })}</p>}
          {heatmap && missingHeatEvents > 0 && <p role="status" className="text-sm text-muted-foreground">{t('tacticalMap.heatMissing', { count: n(missingHeatEvents) })}</p>}
          {!heatmap && data?.eventStatus === 'Complete' && events.length > plotted.length && <p role="status" className="text-sm text-muted-foreground">{t('tacticalMap.missing', { count: n(events.length - plotted.length) })}</p>}
          {!heatmap && events.length > 0 && <div className="flex flex-col gap-2">
            {selected?.positionStatus !== 'Complete' && <p role="status" className="text-sm text-muted-foreground">{t('tacticalMap.states.unavailable')}</p>}
            <Label htmlFor="opening-duel-selection">{t('tacticalMap.duel')}</Label>
            <Select value={selected ? openingDuelKey(selected) : ''} dir={i18n.dir()} onValueChange={setSelection}>
              <SelectTrigger id="opening-duel-selection" className="w-full"><SelectValue/></SelectTrigger>
              <SelectContent><SelectGroup>{events.map(e => <SelectItem key={openingDuelKey(e)} value={openingDuelKey(e)}>{t('tacticalMap.round', { round: n(e.roundNumber) })} · {e.killer.name} → {e.victim.name}</SelectItem>)}</SelectGroup></SelectContent>
            </Select>
          </div>}
          {!heatmap && selected && <section aria-label={t('tacticalMap.details')} className="grid min-w-0 gap-4 rounded-lg border p-4 sm:grid-cols-2">
            {[{ key: 'killer', person: selected.killer, position: selected.killerPosition }, { key: 'victim', person: selected.victim, position: selected.victimPosition }].map(({ key, person, position }) => <div key={key} className="flex min-w-0 flex-col gap-1">
              <span className={'text-xs font-medium ' + (key === 'killer' ? 'text-primary' : 'text-destructive')}>{t(key === 'killer' ? 'tacticalMap.killer' : 'tacticalMap.victim')}</span>
              <strong className="break-words text-sm">{person.name}</strong><span className="text-xs text-muted-foreground">{team(person.team)} · {side(person.side)}</span>
              {position && <span className="text-xs tabular-nums text-muted-foreground">{t('tacticalMap.elevation')}: {n(position.z)}</span>}
            </div>)}
            <p className="text-sm"><span className="text-muted-foreground">{t('tacticalMap.weapon')}: </span>{weaponCatalog.find(w => w.id === selected.weapon)?.name ?? selected.weapon}</p>
            <p className="text-sm"><span className="text-muted-foreground">{t('tacticalMap.outcome')}: </span>{selected.roundWinner ? team(selected.roundWinner) : t('tacticalMap.unknown')}</p>
          </section>}
        </TabsContent>
      </div>
    </CardContent>
  </Card></Tabs>
}
