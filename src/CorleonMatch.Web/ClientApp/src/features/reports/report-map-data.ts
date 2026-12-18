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
