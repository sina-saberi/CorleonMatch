import { mapCatalog } from '@/features/tournaments/tournament-catalog'
import { rankPlayers, type ReportMatch } from './report-data'

export function mapReport(matches:ReportMatch[]){
  return [...new Set(matches.map(m=>m.map))].map(map=>{
    const games=matches.filter(m=>m.map===map)
    const players=rankPlayers(games)
    const kills=players.reduce((sum,p)=>sum+p.kills,0)
    const deaths=players.reduce((sum,p)=>sum+p.deaths,0)
    const sides=(['ct','t'] as const).map(side=>{
      const entries=games.flatMap(m=>m.players.filter(p=>p.side===side))
      return {side,kills:entries.reduce((sum,p)=>sum+p.kills,0),deaths:entries.reduce((sum,p)=>sum+p.deaths,0)}
    })
    return {map,image:mapCatalog.find(m=>m.name===map)?.image,matches:games.length,users:players.length,kills,deaths,share:games.length/matches.length,sides,players}
  }).sort((a,b)=>b.matches-a.matches||b.kills-a.kills)
}
