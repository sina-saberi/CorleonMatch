import { weaponCatalog } from '@/features/tournaments/tournament-catalog'
import type { ReportMatch } from './report-data'
import type { PlayerAccount } from '@/features/players/player-preview-store'

type Counters = { kills:number; shots:number; hits:number; headshotKills:number }
type PlayerCounters = Counters & { player:PlayerAccount }
const empty = ():Counters => ({kills:0,shots:0,hits:0,headshotKills:0})
const ratio = (a:number,b:number) => b ? a/b : 0
const add = (a:Counters,b:Counters) => { a.kills+=b.kills; a.shots+=b.shots; a.hits+=b.hits; a.headshotKills+=b.headshotKills }
const metrics = (v:Counters) => ({...v,accuracy:ratio(v.hits,v.shots),headshots:ratio(v.headshotKills,v.kills),killsPer100Shots:ratio(v.kills,v.shots)*100})
const catalog = weaponCatalog.filter(w=>w.id!=='g3sg1')
const weights:Record<string,number>={ak47:25,m4a1:25,deagle:17,awp:15,usp:8,glock:8,mp5navy:4,famas:3,galil:3,p90:3,scout:3,sg552:2,aug:2}
// Stable UI fixtures allocated from the filtered match kills. All counters are aggregated before calculating ratios.
function hash(value:string){let n=2166136261;for(let i=0;i<value.length;i++)n=Math.imul(n^value.charCodeAt(i),16777619);return n>>>0}

export function weaponReport(matches:ReportMatch[]){
  const buckets=new Map(catalog.map(weapon=>[weapon.id,{weapon,total:empty(),players:new Map<string,PlayerCounters>()}]))
  for(const match of matches)for(const entry of match.players){
    const choices=catalog.filter(w=>entry.side==='t'?!['m4a1','famas','aug','usp','fiveseven','tmp','sg550'].includes(w.id):!['ak47','galil','sg552','glock','elite','mac10'].includes(w.id))
    const pool=choices.flatMap(w=>Array.from({length:weights[w.id]??1},()=>w))
    const seed=match.id+entry.player.id+entry.side
    for(let i=0;i<entry.kills;i++){
      const random=hash(seed+':'+i)
      const weapon=pool[random%pool.length]
      const sniper=weapon.category==='snipers'
      const hits=sniper?1+random%2:2+random%4
      const shots=hits+1+(random>>>8)%(sniper?4:14)
      const headshotKills=Number((random>>>16)%100<(sniper?28:49))
      const stat={kills:1,shots,hits,headshotKills}
      const bucket=buckets.get(weapon.id)!
      const player=bucket.players.get(entry.player.id)??{...empty(),player:entry.player}
      add(player,stat);add(bucket.total,stat);bucket.players.set(entry.player.id,player)
    }
  }
  const totalKills=[...buckets.values()].reduce((sum,b)=>sum+b.total.kills,0)
  return [...buckets.values()].filter(b=>b.total.shots>0).map(b=>({
    ...b.weapon,weapon:b.weapon.name,...metrics(b.total),killShare:ratio(b.total.kills,totalKills),users:b.players.size,
    players:[...b.players.values()].map(p=>({...metrics(p),player:p.player,name:p.player.name})).sort((a,b)=>b.kills-a.kills||b.accuracy-a.accuracy)
  })).sort((a,b)=>b.kills-a.kills||a.name.localeCompare(b.name))
}
