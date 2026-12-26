import { lazy, useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { TacticalMap } from '@/components/organisms/tactical-map'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { TooltipProvider } from '@/components/ui/tooltip'
import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { tacticalMaps } from '@/constants/tactical-maps'
import { mapHeatmapPoint } from '@/lib/map-heatmap'
import { formatNumber } from '@/lib/number-format'
import { worldToMapLatLng, type TacticalMapDataState } from '@/lib/tactical-map'
import { resolveLanguage } from '@/localization/i18n'
import type { ReportMatch } from './report-data'
import { spatialReport, type MapHeatmapMode } from './report-map-data'

const MapHeatmapLayer = lazy(() => import('@/components/organisms/map-heatmap-layer').then(module => ({ default: module.MapHeatmapLayer })))

export function ReportMapHeatmap({ matches, map, maps, onMapChange }: {
  matches: ReportMatch[]; map: string; maps: string[]; onMapChange: (map: string) => void
}) {
  const { t, i18n } = useTranslation()
  const id = useId()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const n = (value: number | string) => formatNumber(Number(value), language)
  const [mode, setMode] = useState<MapHeatmapMode>('killLocations')
  const [selection, setSelection] = useState('all')
  const players = [...new Map(matches.filter(m => m.map === map).flatMap(m => m.players).map(p => [p.player.id, p.player])).values()]
    .sort((a, b) => a.name.localeCompare(b.name))
  const player = players.some(p => p.id === selection) ? selection : 'all'
  const report = spatialReport(matches, map, mode, player === 'all' ? undefined : player)
  const metadata = tacticalMaps[map]
  const missing = report.cells.filter(cell => !metadata || !worldToMapLatLng(metadata, mapHeatmapPoint(cell, report.cellSize)))
    .reduce((sum, cell) => sum + Number(cell.count), 0)
  const state: TacticalMapDataState = report.status === 'NotRecorded' ? 'unavailable'
    : report.cells.length === 0 ? report.status === 'Complete' ? 'empty' : 'unavailable'
      : missing === Number(report.matchingEvents) ? 'unavailable' : 'ready'

  return <Card className="min-w-0 border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-1">{t('reports.heatmap')} · {map}
      <TooltipProvider><StatisticExplanation label={t('statisticsPage.helpLabel', { statistic: t('reports.heatmap') })} explanation={t('tacticalMap.heatExplanation')}/></TooltipProvider>
    </CardTitle></CardHeader>
    <CardContent className="flex min-w-0 flex-col gap-4 lg:flex-row lg:items-start">
      <div className="min-w-0 flex-1"><TacticalMap mapId={map} state={state} emptyMessage={t('tacticalMap.heatEmpty')}>
        {context => <MapHeatmapLayer context={context} report={report}/>}
      </TacticalMap></div>
      <div className="flex min-w-0 flex-1 flex-col gap-4">
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <div className="flex min-w-0 flex-col gap-2">
            <Label htmlFor={`${id}-map`}>{t('reports.map')}</Label>
            <Select value={map} dir={i18n.dir()} onValueChange={value => { setSelection('all'); onMapChange(value) }}>
              <SelectTrigger id={`${id}-map`} className="w-full bg-background dark:bg-background"><SelectValue>{map}</SelectValue></SelectTrigger>
              <SelectContent><SelectGroup>{maps.map(value => <SelectItem key={value} value={value}>{value}</SelectItem>)}</SelectGroup></SelectContent>
            </Select>
          </div>
          <div className="flex min-w-0 flex-col gap-2">
            <Label htmlFor={`${id}-mode`}>{t('tacticalMap.role')}</Label>
            <Select value={mode} dir={i18n.dir()} onValueChange={value => { if (value === 'killLocations' || value === 'deathLocations') setMode(value) }}>
              <SelectTrigger id={`${id}-mode`} className="w-full bg-background dark:bg-background"><SelectValue>{t(mode === 'killLocations' ? 'tacticalMap.kills' : 'tacticalMap.deaths')}</SelectValue></SelectTrigger>
              <SelectContent><SelectGroup>
                <SelectItem value="killLocations">{t('tacticalMap.kills')}</SelectItem>
                <SelectItem value="deathLocations">{t('tacticalMap.deaths')}</SelectItem>
              </SelectGroup></SelectContent>
            </Select>
          </div>
          <div className="flex min-w-0 flex-col gap-2 sm:col-span-2">
            <Label htmlFor={`${id}-player`}>{t('tournamentStats.player')}</Label>
            <Select value={player} dir={i18n.dir()} onValueChange={setSelection}>
              <SelectTrigger id={`${id}-player`} className="w-full bg-background dark:bg-background"><SelectValue>{player === 'all' ? t('tacticalMap.allPlayers') : players.find(p => p.id === player)?.name}</SelectValue></SelectTrigger>
              <SelectContent><SelectGroup><SelectItem value="all">{t('tacticalMap.allPlayers')}</SelectItem>
                {players.map(p => <SelectItem key={p.id} value={p.id}>{p.name}</SelectItem>)}
              </SelectGroup></SelectContent>
            </Select>
          </div>
        </div>
        {report.status !== 'NotRecorded' && <p role="status" className="text-sm tabular-nums text-muted-foreground">{t('tacticalMap.heatSummary', { count: n(report.matchingEvents ?? 0) })}</p>}
        {report.status === 'Partial' && <p role="status" className="text-sm tabular-nums text-muted-foreground">{t('reports.heatmapCoverage', { covered: n(report.coveredPlayers), total: n(report.totalPlayers) })}</p>}
        {missing > 0 && <p role="status" className="text-sm tabular-nums text-muted-foreground">{t('tacticalMap.heatMissing', { count: n(missing) })}</p>}
      </div>
    </CardContent>
  </Card>
}
