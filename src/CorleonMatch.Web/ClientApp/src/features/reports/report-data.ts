import moment from 'moment-jalaali'
import type { PlayerAccount } from '@/features/players/player-preview-store'
import type { TournamentPreview } from '@/features/tournaments/tournament-preview-data'
import { previewPlayers } from '@/features/players/player-preview-data'

export type ReportFilters = {period:'thisMonth'|'lastMonth'|'allTime'|'custom';from:string;to:string;tournament:string;map:string;side:string}
export const defaultFilters:ReportFilters={period:'thisMonth',from:'',to:'',tournament:'all',map:'all',side:'all'}
export type ReportMatch={id:string;date:string;tournament:string;map:string;players:{player:PlayerAccount;kills:number;deaths:number;wins:number;side:'t'|'ct';rating:number;change:number}[]}

// Deterministic UI fixtures. Replace with demo-derived report queries.
export function reportMatches(players:PlayerAccount[], tournaments:TournamentPreview[]):ReportMatch[]{
  return tournaments.slice().sort((a,b)=>a.date.localeCompare(b.date)).flatMap((cup,ci)=>cup.maps.slice(0,cup.completedMatches).map((map,mi)=>({
    id:cup.id+'-'+mi,date:cup.date,tournament:cup.id,map,
    players:previewPlayers.slice(0,cup.players).flatMap((fixture,pi)=>{
      const player=players.find(p=>p.id===fixture.id)
      if(!player)return []
      const win=(pi+mi+ci)%3!==1
      const kills=Math.max(1,Math.round(player.kills/Math.max(1,player.matches))+((mi+pi*3+ci)%7)-3)
      const deaths=Math.max(1,Math.round(player.deaths/Math.max(1,player.matches))+((mi+pi+ci)%5)-2)
      const change=win?18+((pi+mi)%13):-10-((pi+mi)%8)
      const rating=player.rating-(tournaments.length-1-ci)*35-(2-mi)*8
      return (['t','ct'] as const).map((side,si)=>({player,side,kills:si?Math.floor(kills/2):Math.ceil(kills/2),deaths:si?Math.floor(deaths/2):Math.ceil(deaths/2),wins:Number(win),rating,change}))
    })
  })))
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
