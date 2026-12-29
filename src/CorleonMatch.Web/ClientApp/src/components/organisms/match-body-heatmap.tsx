import { ContentState } from '@/components/organisms/content-state'
import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { RotateCcw } from 'lucide-react'
import type { BodyRegionStatistics, TournamentResults } from '@/api/generated/models'
import { useGetTournamentBodyHeatmap } from '@/api/generated/tournament-results/tournament-results'
import { BodyHeatmap } from '@/components/organisms/body-heatmap'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { silhouetteRegions, type SilhouetteRegion } from '@/constants/body-regions'
import { StickyReportFilters } from '@/components/organisms/sticky-report-filters'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog, weaponCatalog } from '@/constants/game-catalog'

const emptyFilters = { map: 'all', team: 'all', player: 'all', weapon: 'all' }
const nonBodyRegions = ['Generic', 'Unknown', 'Unsupported'] as const
type Region = SilhouetteRegion | typeof nonBodyRegions[number]

/** Match weapon body reporting, using the existing sticky filter shell and generated queries. */
export function MatchBodyHeatmap({ results, deathmatch = false }: { results: TournamentResults; deathmatch?: boolean }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const scopeRef = useRef<HTMLDivElement>(null)
  const [filters, setFilters] = useState(emptyFilters)
  const [metric, setMetric] = useState<'hits' | 'damage'>('hits')
  const [region, setRegion] = useState<SilhouetteRegion>('Head')
  const optional = (value: string) => value === 'all' ? undefined : value
  // Revision IDs in the query key refresh this report after historical reprocessing.
  const revisions = results.maps.map(m => m.analysis?.id ?? m.analysisStatus)
  const params = { mapId: optional(filters.map), team: optional(filters.team), player: optional(filters.player), weapon: optional(filters.weapon) }
  const query = useGetTournamentBodyHeatmap(results.tournamentId, params, {
    query: { queryKey: ['tournament-body-heatmap', results.tournamentId, params, revisions], staleTime: 30_000 },
  })
  const data = query.data
  const mode = metric === 'damage' && data?.damageStatus === 'Complete' ? 'damage' : 'hits'
  const status = mode === 'hits' ? data?.hitStatus : data?.damageStatus
  const maps = results.maps.filter(m => filters.map === 'all' || m.tournamentMapId === filters.map)
  const players = [...new Map(maps.flatMap(m => m.players).filter(p => filters.team === 'all' || p.team === filters.team).map(p => [p.userId, p])).values()]
  const weapons = [...new Set(maps.flatMap(m => m.statistics?.bodyHits?.hits.map(h => h.weapon) ?? []))].sort()
  const n = (value: number | string | null | undefined, percent = false) => value == null ? t('bodyHeatmap.unavailable')
    : formatNumber(Number(value), language, percent ? { style: 'percent', maximumFractionDigits: 1 } : {})
  const row = (id: string) => data?.regions.find(r => r.region === id)
  const heat = (r?: BodyRegionStatistics) => mode === 'hits' ? r?.hitPercentage : r?.damagePercentage
  const value = (r?: BodyRegionStatistics) => mode === 'hits' ? r?.hits : r?.effectiveEnemyDamage
  // Only an explicit measured zero is neutral; a missing region/percentage stays unavailable.
  const intensity = (id: SilhouetteRegion) => {
    const r = row(id)
    const count = value(r)
    if (status !== 'Complete' || count == null) return null
    return Number(count) === 0 ? 0 : heat(r) == null ? null : Number(heat(r))
  }
  const label = (id: Region) => t(`bodyHeatmap.regions.${id}`)
  const description = (id: SilhouetteRegion) => `${label(id)}: ${n(value(row(id)))} · ${n(heat(row(id)), true)}`
  const selected = row(region)
  const maximum = Math.max(0, ...silhouetteRegions.map(id => Number(heat(row(id)) ?? 0)))
  const select = (key: keyof typeof filters, title: string, all: string, options: { value: string; label: string }[]) => <div className="flex min-w-0 flex-col gap-2">
    <Label htmlFor={'body-filter-' + key}>{title}</Label>
    <Select value={filters[key]} dir={i18n.dir()} onValueChange={v => setFilters(old => ({ ...old, [key]: v, ...(key === 'map' || key === 'team' ? { player: 'all', weapon: 'all' } : {}) }))}>
      <SelectTrigger id={'body-filter-' + key} className="w-full bg-background dark:bg-background"><SelectValue/></SelectTrigger>
      <SelectContent><SelectGroup><SelectItem value="all">{all}</SelectItem>{options.map(o => <SelectItem key={o.value} value={o.value}>{o.label}</SelectItem>)}</SelectGroup></SelectContent>
    </Select>
  </div>
  return <Card ref={scopeRef} className="min-w-0 overflow-visible border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-1">{t('bodyHeatmap.title')}<StatisticExplanation label={t('statisticsPage.helpLabel', { statistic: t('bodyHeatmap.title') })} explanation={t('bodyHeatmap.explanation')}/></CardTitle></CardHeader>
    <StickyReportFilters id="body-heatmap-filters" label={t('reports.filters')} scopeRef={scopeRef} embedded>
      <div className="grid grid-cols-2 gap-3 xl:grid-cols-5">
        {select('map', t('reports.map'), t('reports.allMaps'), results.maps.map(m => ({ value: m.tournamentMapId, label: mapCatalog.find(c => c.id === m.name)?.name ?? m.name })))}
        {!deathmatch && select('team', t('tournamentDetails.team'), t('bodyHeatmap.allTeams'), ['Alpha', 'Bravo'].map(team => ({ value: team, label: t(team === 'Alpha' ? 'operations.alpha' : 'operations.bravo') })))}
        {select('player', t('tournamentStats.player'), t('bodyHeatmap.allPlayers'), players.map(p => ({ value: p.userId, label: p.name })))}
        {select('weapon', t('reports.weapon'), t('bodyHeatmap.allWeapons'), weapons.map(w => ({ value: w, label: weaponCatalog.find(c => c.id === w)?.name ?? w })))}
        <Button type="button" variant="outline" className="col-span-2 self-end xl:col-span-1" onClick={() => setFilters(emptyFilters)}><RotateCcw/>{t('reports.reset')}</Button>
      </div>
    </StickyReportFilters>
      <CardContent className="flex flex-col gap-4">
        <div className="flex flex-wrap gap-2" role="group" aria-label={t('bodyHeatmap.metric')}>
          {data?.hitStatus === 'Complete' && <Button type="button" size="sm" variant={mode === 'hits' ? 'default' : 'outline'} aria-pressed={mode === 'hits'} onClick={() => setMetric('hits')}>{t('bodyHeatmap.hitDistribution')}</Button>}
          {data?.damageStatus === 'Complete' && <Button type="button" size="sm" variant={mode === 'damage' ? 'default' : 'outline'} aria-pressed={mode === 'damage'} onClick={() => setMetric('damage')}>{t('bodyHeatmap.damageDistribution')}</Button>}
        </div>
        {query.isError ? <ContentState mode="error" message={t('common.connectionError')} /> : query.isPending ? <ContentState mode="loading" message={t('common.loading')} /> : <>
          {status !== 'Complete' && <ContentState mode={status === 'empty' ? 'empty' : status === 'empty' ? 'empty' : 'empty'} message={t(status === 'PendingAnalysis' ? 'statisticsPage.states.PendingAnalysis' : status === 'NotRecorded' ? 'statisticsPage.states.NotRecorded' : 'statisticsPage.states.IncompleteEvidence')} />}
          {data?.hitStatus === 'Complete' && data.damageStatus !== 'Complete' && <ContentState mode="error" message={t('bodyHeatmap.damageUnavailable')} />}
          {status === 'Complete' && Number(mode === 'hits' ? data?.totalHits : data?.totalDamage) === 0 && <p role="status" className="text-sm text-muted-foreground">{t('bodyHeatmap.noObservations')}</p>}
          <div className="grid gap-6 md:grid-cols-2">
            <BodyHeatmap regions={silhouetteRegions.map(id => ({ id, label: label(id), value: intensity(id), description: description(id) }))}
              selected={region} onSelect={setRegion}
              help={<StatisticExplanation label={t('statisticsPage.helpLabel', { statistic: t('bodyHeatmap.distribution') })} explanation={t('bodyHeatmap.silhouette')}/>}
              labels={{ title: t('bodyHeatmap.distribution'), legend: t('bodyHeatmap.intensity'), low: n(0, true), high: n(maximum, true), zero: t('bodyHeatmap.neutral'), unavailable: t('bodyHeatmap.hatched') }}/>
            <div className="flex min-w-0 flex-col gap-4">
              <div aria-live="polite" aria-atomic="true" className="rounded-lg border bg-background/30 p-4">
                <h3 className="mb-3 font-semibold">{label(region)}</h3>
                <dl className="grid grid-cols-2 gap-3 text-sm">
                  <dt className="text-muted-foreground">{t('bodyHeatmap.hits')}</dt><dd className="text-end tabular-nums">{n(selected?.hits)}</dd>
                  <dt className="text-muted-foreground">{t('bodyHeatmap.hitShare')}</dt><dd className="text-end tabular-nums">{n(selected?.hitPercentage, true)}</dd>
                  <dt className="text-muted-foreground">{t('bodyHeatmap.damage')}</dt><dd className="text-end tabular-nums">{n(selected?.effectiveEnemyDamage)}</dd>
                  <dt className="text-muted-foreground">{t('bodyHeatmap.damageShare')}</dt><dd className="text-end tabular-nums">{n(selected?.damagePercentage, true)}</dd>
                </dl>
              </div>
              <p className="text-xs text-muted-foreground">{t('bodyHeatmap.totals', { hits: n(data?.totalHits), damage: n(data?.totalDamage) })}</p>
              <div className="overflow-x-auto"><table className="w-full text-xs">
                <caption className="pb-2 text-start text-muted-foreground">{t('bodyHeatmap.otherRegions')}</caption>
                <thead><tr className="border-b"><th scope="col" className="p-2 text-start">{t('bodyHeatmap.region')}</th><th scope="col" className="p-2 text-end">{t(mode === 'hits' ? 'bodyHeatmap.hits' : 'bodyHeatmap.damage')}</th><th scope="col" className="p-2 text-end">{t('bodyHeatmap.share')}</th></tr></thead>
                <tbody>{nonBodyRegions.map(id => <tr key={id} className="border-b last:border-0"><th scope="row" className="p-2 text-start font-normal">{label(id)}</th><td className="p-2 text-end tabular-nums">{n(value(row(id)))}</td><td className="p-2 text-end tabular-nums">{n(heat(row(id)), true)}</td></tr>)}</tbody>
              </table></div>
            </div>
          </div>
        </>}
      </CardContent>
  </Card>
}
