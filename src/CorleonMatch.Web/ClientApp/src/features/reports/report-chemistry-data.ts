import { compareMetric, sumKnown, reportRatio, type ReportMatch, type ReportPlayer } from './report-data'

type TeamResult={id:string;match:ReportMatch;team:number;players:ReportPlayer[];won:boolean;draw:boolean}
type Pair={id:string;first:ReportPlayer;second:ReportPlayer;together:number;pairWins:number;kills:(number|null)[];deaths:(number|null)[];history:TeamResult[]}
export const pairId=(a:string,b:string)=>JSON.stringify([a,b].sort())

export function chemistryReport(matches:ReportMatch[]){
  const teams:TeamResult[]=matches.flatMap(match=>(['Alpha','Bravo'] as const).flatMap((side,team)=>{
    const roster=match.players.filter(p=>p.team===side)
    return roster.length?[{id:match.id+':'+side,match,team,players:roster.map(p=>p.player),
      won:side==='Alpha'?match.alpha>match.bravo:match.bravo>match.alpha,draw:match.alpha===match.bravo}]:[]
  }))
  const pairs=new Map<string,Pair>()
  for(const team of teams)for(let i=0;i<team.players.length;i++)for(let j=i+1;j<team.players.length;j++){
    const ordered=[team.players[i],team.players[j]].sort((a,b)=>a.id.localeCompare(b.id))
    const first=ordered[0],second=ordered[1],id=pairId(first.id,second.id)
    const row=pairs.get(id)??{id,first,second,together:0,pairWins:0,kills:[],deaths:[],history:[]}
    const stats=team.match.players.filter(e=>e.player.id===first.id||e.player.id===second.id)
    row.together++;row.pairWins+=Number(team.won)
    row.kills.push(sumKnown(stats.map(e=>e.kills)));row.deaths.push(sumKnown(stats.map(e=>e.deaths)))
    row.history.push(team);pairs.set(id,row)
  }
  return {teams,players:[...new Map(teams.flatMap(t=>t.players.map(p=>[p.id,p] as const))).values()].sort((a,b)=>a.name.localeCompare(b.name)||a.id.localeCompare(b.id)),
    pairs:[...pairs.values()].map(p=>{
      const covered=p.kills.flatMap((kills,i)=>kills!=null&&p.deaths[i]!=null?[{kills,deaths:p.deaths[i]}]:[])
      return {...p,pairWinRate:p.pairWins/p.together,combinedKd:reportRatio(sumKnown(covered.map(row=>row.kills)),sumKnown(covered.map(row=>row.deaths)))}
    })
      .sort((a,b)=>b.pairWinRate-a.pairWinRate||b.together-a.together||compareMetric(a.combinedKd,b.combinedKd,false)||a.id.localeCompare(b.id))}
}
