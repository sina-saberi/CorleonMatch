import type { ReportMatch } from './report-data'
import type { PlayerAccount } from '@/features/players/player-preview-store'

export const purchaseCategories=['primaryWeapons','secondaryWeapons','armor','grenades','equipment'] as const
export const buyTypes=['eco','force','full'] as const
type Category=typeof purchaseCategories[number]
type BuyType=typeof buyTypes[number]
type Round={player:PlayerAccount;match:string;map:string;type:BuyType;spent:number;kills:number;won:number;purchases:Record<Category,number>}
const sum=(values:number[])=>values.reduce((a,b)=>a+b,0)

// TODO(BACKEND_REPORT): purchases and economic rounds are unavailable; never generate sample rounds.
export function economyReport(_matches:ReportMatch[]){
  const matches:ReportMatch[]=[]
  const rounds:Round[]=[]
  const totals=(data:Round[])=>{
    const spending=sum(data.map(r=>r.spent)),kills=sum(data.map(r=>r.kills)),wins=sum(data.map(r=>r.won))
    return {rounds:data.length,spending,kills,wins,averagePurchase:data.length?spending/data.length:0,costPerKill:kills?spending/kills:null,roundWinRate:data.length?wins/data.length:0}
  }
  return {total:totals(rounds),categories:purchaseCategories.map(key=>({key,spending:sum(rounds.map(r=>r.purchases[key]))})),types:buyTypes.map(key=>({key,...totals(rounds.filter(r=>r.type===key))})),matches:matches.map(m=>({id:m.id,map:m.map,...totals(rounds.filter(r=>r.match===m.id))})),players:[...new Map(rounds.map(r=>[r.player.id,r.player])).values()].map(player=>({player,name:player.name,...totals(rounds.filter(r=>r.player.id===player.id))}))}
}
