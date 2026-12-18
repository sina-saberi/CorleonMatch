import { withinReportPeriod } from '@/lib/date-time'
import type { HistoricalMapResult, PlayerCombatBreakdown, PlayerWeaponResult } from '@/api/generated/models'

export type ReportFilters = {period:'thisMonth'|'lastMonth'|'allTime'|'custom';from:string;to:string;tournament:string;map:string;side:string}
export const defaultFilters:ReportFilters={period:'thisMonth',from:'',to:'',tournament:'all',map:'all',side:'all'}
export type ReportPlayer = {id:string;name:string;avatar?:string}
export type ReportMatch={id:string;date:string;tournament:string;tournamentName:string;map:string;alpha:number;bravo:number;players:{
  player:ReportPlayer;kills:number|null;deaths:number|null;wins:number;team:string;rating:number|null;change:number|null;
  weapons:PlayerWeaponResult[]|null;breakdown:PlayerCombatBreakdown|null
}[]}
export const sumKnown = (values:(number|null)[]):number|null => values.length===0||values.some(v=>v==null)?null:values.reduce<number>((s,v)=>s+v!,0)
export const reportRatio = (a:number|null,b:number|null) => a==null||b==null||b===0?null:a/b
export const compareMetric = (a:string|number|null,b:string|number|null,asc:boolean) =>
  a==null?b==null?0:1:b==null?-1:(typeof a==='string'?a.localeCompare(String(b)):a-Number(b))*(asc?1:-1)

export function reportMatches(rows:HistoricalMapResult[]):ReportMatch[]{
  const mapped = rows.map(({tournamentId,tournamentName,evidenceReceivedDate,evidenceReceivedTime,result:m})=>({
    id:m.mapMatchId!,tournament:tournamentId,tournamentName,map:m.name,
    // Capture receipt is the persisted historical clock; reprocessing never changes it.
    // Undated results remain available in all-time.
    date:evidenceReceivedDate&&evidenceReceivedTime?`${evidenceReceivedDate}T${evidenceReceivedTime}Z`:'',
    alpha:Number(m.alphaScore),bravo:Number(m.bravoScore),
    players:m.players.map(p=>({player:{id:p.userId,name:p.name},team:p.team,
      kills:p.kills==null?null:Number(p.kills),deaths:p.deaths==null?null:Number(p.deaths),
      wins:Number(p.team==='Alpha'?Number(m.alphaScore)>Number(m.bravoScore):Number(m.bravoScore)>Number(m.alphaScore)),
      rating:null,change:null,weapons:p.combatBreakdown?.weapons??null,breakdown:p.combatBreakdown??null}))
  }))
  return [...new Map(mapped.map(m=>[m.id,m])).values()].sort((a,b)=>a.date.localeCompare(b.date)||a.id.localeCompare(b.id))
}

export function filterMatches(matches:ReportMatch[],filters:ReportFilters,persian:boolean){
  return matches.filter(match=>{
    const valid=withinReportPeriod(match.date,filters.period,filters.from,filters.to,persian?'fa':'en')
    return valid&&(filters.tournament==='all'||match.tournament===filters.tournament)&&(filters.map==='all'||match.map===filters.map)
  }).map(match=>filters.side==='all'?match:{...match,players:match.players.flatMap(p=>{
    const slice=p.breakdown?.sides.find(s=>s.side===filters.side)
    if(slice&&Number(slice.rounds)===0)return []
    return [{...p,kills:slice?Number(slice.kills):null,deaths:slice?Number(slice.deaths):null,weapons:slice?.weapons??null,breakdown:p.breakdown?{...p.breakdown,sides:slice?[slice]:[]}:null}]
  })})
}

export function rankPlayers(matches:ReportMatch[]){
  const ids=[...new Set(matches.flatMap(m=>m.players.map(p=>p.player.id)))]
  return ids.map(id=>{
    const entries=matches.flatMap(m=>m.players.filter(p=>p.player.id===id))
    const kills=sumKnown(entries.map(e=>e.kills)),deaths=sumKnown(entries.map(e=>e.deaths))
    const wins=entries.reduce((s,e)=>s+e.wins,0)
    return {player:entries.at(-1)!.player,matches:entries.length,kills,deaths,wins,rating:null as number|null,
      change:null as number|null,kd:reportRatio(kills,deaths),winRate:wins/entries.length,name:entries.at(-1)!.player.name}
  }).sort((a,b)=>compareMetric(a.kills,b.kills,false)||a.player.id.localeCompare(b.player.id)).map((p,i)=>({...p,rank:p.kills==null?null:i+1}))
}
