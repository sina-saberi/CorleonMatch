import { reportRatio, type ReportMatch } from '@/features/reports/report-data'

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
