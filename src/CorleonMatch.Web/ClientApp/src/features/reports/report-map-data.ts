import { mapCatalog } from '@/features/tournaments/tournament-catalog'
import type { MapHeatmapReport } from '@/api/generated/models'
import { sumKnown, compareMetric, rankPlayers, type ReportMatch } from './report-data'

export function mapReport(matches:ReportMatch[]){
  return [...new Set(matches.map(m=>m.map))].map(map=>{
    const games=matches.filter(m=>m.map===map)
    const players=rankPlayers(games)
    const kills=games.every(m=>m.players.length>0)?sumKnown(players.map(p=>p.kills)):null
    const deaths=games.every(m=>m.players.length>0)?sumKnown(players.map(p=>p.deaths)):null
    const sides=(['ct','t'] as const).map(side=>{
      const entries=games.flatMap(m=>m.players.map(p=>p.breakdown?.sides.find(s=>s.side===side)))
      return {side,kills:sumKnown(entries.map(e=>e?Number(e.kills):null)),deaths:sumKnown(entries.map(e=>e?Number(e.deaths):null))}
    })
    return {map,image:mapCatalog.find(m=>m.name===map)?.image,matches:games.length,users:players.length,kills,deaths,share:games.length/matches.length,sides,players}
  }).sort((a,b)=>b.matches-a.matches||compareMetric(a.kills,b.kills,false))
}

export type MapHeatmapMode = 'killLocations' | 'deathLocations'

export function spatialReport(matches: ReportMatch[], map: string, mode: MapHeatmapMode, player?: string): MapHeatmapReport {
  const entries = matches.filter(match => match.map === map).flatMap(match => match.players)
    .filter(entry => player === undefined || entry.player.id === player)
  const covered = entries.filter(entry => entry.locations != null)
  const all = covered.flatMap(entry => entry.locations ?? [])
  const cells = new Map<string, { x: number; y: number; count: number }>()
  for (const point of all.filter(point => point.kind === mode)) {
    // Keep world Y unchanged: the shared calibrated viewport performs the only axis inversion.
    const x = Number(point.x), y = Number(point.y)
    const key = `${x}:${y}`
    const cell = cells.get(key) ?? { x, y, count: 0 }
    cell.count += Number(point.count)
    cells.set(key, cell)
  }
  return {
    status: covered.length === 0 ? 'NotRecorded' : covered.length === entries.length ? 'Complete' : 'Partial',
    cellSize: 128, coveredPlayers: covered.length, totalPlayers: entries.length,
    matchingEvents: covered.length === 0 ? null : [...cells.values()].reduce((sum, cell) => sum + cell.count, 0),
    cells: [...cells.values()],
  }
}
