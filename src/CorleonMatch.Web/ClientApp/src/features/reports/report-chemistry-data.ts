import type { ReportMatch } from './report-data'
import type { PlayerAccount } from '@/features/players/player-preview-store'

type TeamResult={id:string;match:ReportMatch;team:number;players:PlayerAccount[];won:boolean;kills:number;deaths:number}
type Pair={id:string;first:PlayerAccount;second:PlayerAccount;together:number;pairWins:number;kills:number;deaths:number;history:TeamResult[]}
export const pairId=(a:string,b:string)=>JSON.stringify([a,b].sort())

// TODO(BACKEND_REPORT): no accepted team/pair history is bound. Never invent lineups or winners.
export function chemistryReport(_matches:ReportMatch[]){
  const teams:TeamResult[]=[]
  const pairs=new Map<string,Pair>()
  for(const team of teams)for(let i=0;i<team.players.length;i++)for(let j=i+1;j<team.players.length;j++){
    const first=team.players[i],second=team.players[j],id=pairId(first.id,second.id)
    const row=pairs.get(id)??{id,first,second,together:0,pairWins:0,kills:0,deaths:0,history:[]}
    const stats=team.match.players.filter(e=>e.player.id===first.id||e.player.id===second.id)
    row.together++;row.pairWins+=Number(team.won);row.kills+=stats.reduce((s,e)=>s+e.kills,0);row.deaths+=stats.reduce((s,e)=>s+e.deaths,0);row.history.push(team);pairs.set(id,row)
  }
  return {teams,players:[...new Map(teams.flatMap(t=>t.players.map(p=>[p.id,p] as const))).values()].sort((a,b)=>b.rating-a.rating),pairs:[...pairs.values()].map(p=>({...p,pairWinRate:p.pairWins/p.together,combinedKd:p.deaths?p.kills/p.deaths:p.kills})).sort((a,b)=>b.pairWinRate-a.pairWinRate||b.together-a.together||b.combinedKd-a.combinedKd)}
}
