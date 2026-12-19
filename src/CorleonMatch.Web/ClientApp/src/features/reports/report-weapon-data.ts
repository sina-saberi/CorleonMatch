import { weaponCatalog } from '@/features/tournaments/tournament-catalog'
import type { ReportMatch } from './report-data'
import type { ReportPlayer } from './report-data'

type Counters = { kills:number; headshotKills:number }
type PlayerCounters = Counters & { player:ReportPlayer }
const empty = ():Counters => ({kills:0,headshotKills:0})
const ratio = (a:number,b:number) => b ? a/b : null
const metrics = (v:Counters) => ({...v,shots:null as number|null,hits:null as number|null,accuracy:null as number|null,headshots:ratio(v.headshotKills,v.kills),killsPer100Shots:null as number|null})
const catalog = weaponCatalog
export function weaponReport(matches:ReportMatch[]){
  // Do not publish a partial subset as a complete weapon total.
  if (!matches.length || matches.some(m=>!m.players.length||m.players.some(p=>p.weapons==null))) return []
  const buckets=new Map(catalog.map(weapon=>[weapon.id,{weapon,total:empty(),players:new Map<string,PlayerCounters>()}]))
  for(const entry of matches.flatMap(m=>m.players))for(const event of entry.weapons??[]){
    const bucket=buckets.get(event.weapon)
    const kills=Number(event.kills)
    if(!bucket||kills===0)continue
    bucket.total.kills+=kills;bucket.total.headshotKills+=Number(event.headshots)
    const player=bucket.players.get(entry.player.id)??{...empty(),player:entry.player}
    player.kills+=kills;player.headshotKills+=Number(event.headshots)
    bucket.players.set(entry.player.id,player)
  }
  const totalKills=[...buckets.values()].reduce((sum,b)=>sum+b.total.kills,0)
  return [...buckets.values()].filter(b=>b.total.kills>0).map(b=>({
    ...b.weapon,weapon:b.weapon.name,...metrics(b.total),killShare:ratio(b.total.kills,totalKills),users:b.players.size,
    players:[...b.players.values()].map(p=>({...metrics(p),player:p.player,name:p.player.name})).sort((a,b)=>b.kills-a.kills||a.player.id.localeCompare(b.player.id))
  })).sort((a,b)=>b.kills-a.kills||a.name.localeCompare(b.name))
}
