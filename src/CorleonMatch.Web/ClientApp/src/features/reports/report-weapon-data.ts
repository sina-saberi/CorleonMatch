import { weaponCatalog } from '@/features/tournaments/tournament-catalog'
import { reportRatio, weaponMetrics, type ReportEntry, type ReportMatch } from './report-data'

export function weaponReport(matches: ReportMatch[]) {
  const entries = matches.flatMap(match => match.players)
  if (!entries.length || matches.some(match => !match.players.length) || entries.some(entry => entry.weapons == null)) return []
  const byPlayer = new Map<string, ReportEntry[]>()
  for (const entry of entries) {
    const history = byPlayer.get(entry.player.id) ?? []
    history.push(entry)
    byPlayer.set(entry.player.id, history)
  }
  const rows = weaponCatalog.map(weapon => {
    const total = weaponMetrics(entries, weapon.id)
    const players = [...byPlayer.values()].map(history => ({ ...weaponMetrics(history, weapon.id), player: history[0].player, name: history[0].player.name }))
      .filter(p => p.kills > 0 || (p.shots ?? 0) > 0).sort((a, b) => b.kills - a.kills || a.player.id.localeCompare(b.player.id))
    return { ...weapon, weapon: weapon.name, ...total, users: players.length, players }
  }).filter(row => row.kills > 0 || (row.shots ?? 0) > 0)
  const totalKills = rows.reduce((sum, row) => sum + row.kills, 0)
  return rows.map(row => ({ ...row, killShare: reportRatio(row.kills, totalKills) })).sort((a, b) => b.kills - a.kills || a.name.localeCompare(b.name))
}
