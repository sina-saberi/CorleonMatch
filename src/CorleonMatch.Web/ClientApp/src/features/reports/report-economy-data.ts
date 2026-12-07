import type { ReportMatch } from './report-data'
import type { PlayerAccount } from '@/features/players/player-preview-store'

export const purchaseCategories=['primaryWeapons','secondaryWeapons','armor','grenades','equipment'] as const
export const buyTypes=['eco','force','full'] as const
type Category=typeof purchaseCategories[number]
type BuyType=typeof buyTypes[number]
type Round={player:PlayerAccount;match:string;map:string;type:BuyType;spent:number;kills:number;won:number;purchases:Record<Category,number>}
const hash=(s:string)=>Array.from(s).reduce((h,c)=>Math.imul(h^c.charCodeAt(0),16777619),2166136261)>>>0
const sum=(values:number[])=>values.reduce((a,b)=>a+b,0)

// Deterministic economic fixtures, not a reconstruction of actual purchases.
export function economyReport(matches:ReportMatch[]){
  const rounds:Round[]=matches.flatMap(m=>m.players.flatMap(e=>Array.from({length:8},(_,i)=>{
    const seed=hash(m.id+e.player.id+e.side+i)
    const type:BuyType=i===0||seed%7===0?'eco':seed%4===0?'force':'full'
    const primary=type==='full'?(e.side==='ct'?3100:2500):type==='force'?1500:0
    const purchases={primaryWeapons:primary,secondaryWeapons:type==='eco'?seed%2*650:0,armor:type==='full'?1000:type==='force'?650:0,grenades:type==='full'?600:type==='force'?300:seed%2*200,equipment:e.side==='ct'&&type==='full'&&seed%3===0?200:0}
    const kills=Math.floor(e.kills/8)+(i<e.kills%8?1:0)
    return {player:e.player,match:m.id,map:m.map,type,spent:sum(Object.values(purchases)),kills,won:Number(seed%100<(type==='eco'?28:type==='force'?43:61)),purchases}
  })))
  const totals=(data:Round[])=>{
    const spending=sum(data.map(r=>r.spent)),kills=sum(data.map(r=>r.kills)),wins=sum(data.map(r=>r.won))
    return {rounds:data.length,spending,kills,wins,averagePurchase:data.length?spending/data.length:0,costPerKill:kills?spending/kills:null,roundWinRate:data.length?wins/data.length:0}
  }
  return {total:totals(rounds),categories:purchaseCategories.map(key=>({key,spending:sum(rounds.map(r=>r.purchases[key]))})),types:buyTypes.map(key=>({key,...totals(rounds.filter(r=>r.type===key))})),matches:matches.map(m=>({id:m.id,map:m.map,...totals(rounds.filter(r=>r.match===m.id))})),players:[...new Map(rounds.map(r=>[r.player.id,r.player])).values()].map(player=>({player,name:player.name,...totals(rounds.filter(r=>r.player.id===player.id))}))}
}
