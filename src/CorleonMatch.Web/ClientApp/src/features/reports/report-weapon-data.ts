import { weaponCatalog } from '@/features/tournaments/tournament-catalog'
import type { ReportMatch } from './report-data'
import type { PlayerAccount } from '@/features/players/player-preview-store'

type Counters = { kills:number; shots:number; hits:number; headshotKills:number }
type PlayerCounters = Counters & { player:PlayerAccount }
const empty = ():Counters => ({kills:0,shots:0,hits:0,headshotKills:0})
const ratio = (a:number,b:number) => b ? a/b : 0
const metrics = (v:Counters) => ({...v,accuracy:ratio(v.hits,v.shots),headshots:ratio(v.headshotKills,v.kills),killsPer100Shots:ratio(v.kills,v.shots)*100})
const catalog = weaponCatalog.filter(w=>w.id!=='g3sg1')
// TODO(BACKEND_REPORT): no weapon events are bound; keep counters empty.
export function weaponReport(_matches:ReportMatch[]){
  const buckets=new Map(catalog.map(weapon=>[weapon.id,{weapon,total:empty(),players:new Map<string,PlayerCounters>()}]))
  const totalKills=[...buckets.values()].reduce((sum,b)=>sum+b.total.kills,0)
  return [...buckets.values()].filter(b=>b.total.shots>0).map(b=>({
    ...b.weapon,weapon:b.weapon.name,...metrics(b.total),killShare:ratio(b.total.kills,totalKills),users:b.players.size,
    players:[...b.players.values()].map(p=>({...metrics(p),player:p.player,name:p.player.name})).sort((a,b)=>b.kills-a.kills||b.accuracy-a.accuracy)
  })).sort((a,b)=>b.kills-a.kills||a.name.localeCompare(b.name))
}
