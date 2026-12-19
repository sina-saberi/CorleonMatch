import { reportRatio, weaponMetrics, type ReportMatch } from '@/features/reports/report-data'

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
  const entries = matches.flatMap(match => match.players)
  if (!entries.length || entries.some(entry => entry.weapons == null)) return null
  const ids = new Set(entries.flatMap(entry => [...(entry.weapons ?? []), ...(entry.weaponAccuracy ?? [])].map(w => w.weapon)))
  return [...ids].map(id => ({ id, ...weaponMetrics(entries, id) })).filter(w => w.kills > 0 || (w.shots ?? 0) > 0)
}
