import type { ReportMatch } from './report-data'
import type { PlayerAccount } from '@/features/players/player-preview-store'

type TeamResult={id:string;match:ReportMatch;team:number;players:PlayerAccount[];won:boolean;kills:number;deaths:number}
type Pair={id:string;first:PlayerAccount;second:PlayerAccount;together:number;pairWins:number;kills:number;deaths:number;history:TeamResult[]}
export const pairId=(a:string,b:string)=>JSON.stringify([a,b].sort())

// Stable synthetic match lineups for the presentation layer. Real team IDs/results will come from demo telemetry.
export function chemistryReport(matches:ReportMatch[]){
  const teams:TeamResult[]=matches.flatMap((m)=>{
    const entries=[...new Map(m.players.map(e=>[e.player.id,e.player])).values()]
    const seed=Array.from(m.id).reduce((h,c)=>Math.imul(h^c.charCodeAt(0),16777619),2166136261)>>>0
    const ordered=entries.map((player,i)=>({player,order:Math.imul(seed^(i+1),2654435761)>>>0})).sort((a,b)=>a.order-b.order).map(p=>p.player)
    const groups=[ordered.slice(0,Math.ceil(ordered.length/2)),ordered.slice(Math.ceil(ordered.length/2))]
    const winner=seed%2
    return groups.filter(g=>g.length).map((players,team)=>{
      const stats=m.players.filter(e=>players.some(p=>p.id===e.player.id))
      return {id:m.id+'-'+team,match:m,team,players,won:team===winner,kills:stats.reduce((s,e)=>s+e.kills,0),deaths:stats.reduce((s,e)=>s+e.deaths,0)}
    })
  })
  const pairs=new Map<string,Pair>()
  for(const team of teams)for(let i=0;i<team.players.length;i++)for(let j=i+1;j<team.players.length;j++){
    const first=team.players[i],second=team.players[j],id=pairId(first.id,second.id)
    const row=pairs.get(id)??{id,first,second,together:0,pairWins:0,kills:0,deaths:0,history:[]}
    const stats=team.match.players.filter(e=>e.player.id===first.id||e.player.id===second.id)
    row.together++;row.pairWins+=Number(team.won);row.kills+=stats.reduce((s,e)=>s+e.kills,0);row.deaths+=stats.reduce((s,e)=>s+e.deaths,0);row.history.push(team);pairs.set(id,row)
  }
  return {teams,players:[...new Map(teams.flatMap(t=>t.players.map(p=>[p.id,p] as const))).values()].sort((a,b)=>b.rating-a.rating),pairs:[...pairs.values()].map(p=>({...p,pairWinRate:p.pairWins/p.together,combinedKd:p.deaths?p.kills/p.deaths:p.kills})).sort((a,b)=>b.pairWinRate-a.pairWinRate||b.together-a.together||b.combinedKd-a.combinedKd)}
}
