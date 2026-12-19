import { reportRatio, type ReportMatch } from '@/features/reports/report-data'

export function playerSpending(matches: ReportMatch[], playerId: string) {
  let spending = 0
  let rounds = 0
  let coveredMaps = 0
  for (const match of matches) {
    const player = match.players.find(entry => entry.player.id === playerId)
    if (player?.purchaseSpending == null || player.rounds == null || player.rounds <= 0) continue
    spending += player.purchaseSpending
    rounds += player.rounds
    coveredMaps++
  }
  return { average: reportRatio(spending, rounds), coveredMaps }
}

export function playerWeaponReport(matches:ReportMatch[]) {
  const entries=matches.flatMap(m=>m.players)
  if(!entries.length||entries.some(p=>p.weapons==null))return null
  const weapons=new Map<string,{kills:number;headshotKills:number}>()
  for(const entry of entries)for(const weapon of entry.weapons??[]){
    const counts=weapons.get(weapon.weapon)??{kills:0,headshotKills:0}
    counts.kills+=Number(weapon.kills)
    counts.headshotKills+=Number(weapon.headshots)
    weapons.set(weapon.weapon,counts)
  }
  return [...weapons.entries()].map(([id,counts])=>({id,kills:counts.kills,headshots:reportRatio(counts.headshotKills,counts.kills),accuracy:null as number|null}))
}
