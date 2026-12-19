import { mapCatalog } from '@/features/tournaments/tournament-catalog'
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

export function spatialReport(matches: ReportMatch[], map: string, mode: string) {
  const entries = matches.filter(match => match.map === map).flatMap(match => match.players)
  const covered = entries.filter(entry => entry.locations != null)
  const all = covered.flatMap(entry => entry.locations ?? [])
  const cells = new Map<string, { x: number; y: number; count: number }>()
  for (const point of all.filter(point => point.kind === mode)) {
    const x = Number(point.x), y = -Number(point.y)
    const key = `${x}:${y}`
    const cell = cells.get(key) ?? { x, y, count: 0 }
    cell.count += Number(point.count)
    cells.set(key, cell)
  }
  const extents = all.reduce((box, point) => ({ minX: Math.min(box.minX, Number(point.x)), maxX: Math.max(box.maxX, Number(point.x)),
    minY: Math.min(box.minY, -Number(point.y)), maxY: Math.max(box.maxY, -Number(point.y)) }),
    { minX: Infinity, maxX: -Infinity, minY: Infinity, maxY: -Infinity })
  const bounds = all.length ? { x: extents.minX - 1, y: extents.minY - 1,
    width: extents.maxX - extents.minX + 3, height: extents.maxY - extents.minY + 3 } : null
  return { covered: covered.length, total: entries.length, cells: [...cells.values()], bounds }
}
