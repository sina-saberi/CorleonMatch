import moment from 'moment-jalaali'
import type { PlayerAccount } from '@/features/players/player-preview-store'
import type { TournamentPreview } from '@/features/tournaments/tournament-preview-data'

export type ReportFilters = {period:'thisMonth'|'lastMonth'|'allTime'|'custom';from:string;to:string;tournament:string;map:string;side:string}
export const defaultFilters:ReportFilters={period:'thisMonth',from:'',to:'',tournament:'all',map:'all',side:'all'}
export type ReportMatch={id:string;date:string;tournament:string;map:string;players:{player:PlayerAccount;kills:number;deaths:number;wins:number;side:'t'|'ct';rating:number;change:number}[]}

// TODO(BACKEND_REPORT): return no data until an actual report endpoint is bound.
// Never invent match/player/side results from account totals or map selections.
export function reportMatches(_players:PlayerAccount[], _tournaments:TournamentPreview[]):ReportMatch[]{
  return []
}

export function filterMatches(matches:ReportMatch[],filters:ReportFilters,persian:boolean){
  const now=moment()
  const month=now.clone()
  if(persian)month.jDate(1).startOf('day')
  else month.startOf('month')
  const last=month.clone()
  if(persian)last.jMonth(last.jMonth()-1)
  else last.subtract(1,'month')
  return matches.filter(match=>{
    const date=moment(match.date)
    const valid=filters.period==='allTime'||(filters.period==='thisMonth'&&date.isSameOrAfter(month)&&date.isSameOrBefore(now))||(filters.period==='lastMonth'&&date.isSameOrAfter(last)&&date.isBefore(month))||(filters.period==='custom'&&!!filters.from&&!!filters.to&&date.isSameOrAfter(moment(filters.from,'YYYY-MM-DD').startOf('day'))&&date.isSameOrBefore(moment(filters.to,'YYYY-MM-DD').endOf('day')))
    return valid&&(filters.tournament==='all'||match.tournament===filters.tournament)&&(filters.map==='all'||match.map===filters.map)
  }).map(match=>({...match,players:match.players.filter(p=>filters.side==='all'||p.side===filters.side)}))
}

export function rankPlayers(matches:ReportMatch[]){
  const rows=new Map<string,{player:PlayerAccount;matches:number;kills:number;deaths:number;wins:number;rating:number;change:number}>()
  for(const match of matches){
    const counted=new Set<string>()
    for(const entry of match.players){
      const id=entry.player.id
      const row=rows.get(id)??{player:entry.player,matches:0,kills:0,deaths:0,wins:0,rating:0,change:0}
      row.kills+=entry.kills
      row.deaths+=entry.deaths
      if(!counted.has(id)){row.matches++;row.wins+=entry.wins;row.change+=entry.change;counted.add(id)}
      row.rating=entry.rating
      rows.set(id,row)
    }
  }
  return [...rows.values()].sort((a,b)=>b.rating-a.rating||b.kills-a.kills).map((r,i)=>({...r,rank:i+1,kd:r.deaths?r.kills/r.deaths:r.kills,winRate:r.wins/r.matches,name:r.player.name}))
}
