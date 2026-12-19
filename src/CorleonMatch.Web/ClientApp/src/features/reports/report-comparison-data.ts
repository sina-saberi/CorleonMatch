import { reportRatio, type ReportMatch } from '@/features/reports/report-data'

export function comparisonAccuracy(matches: ReportMatch[], playerId: string) {
  let shots = 0
  let hits = 0
  let coveredMaps = 0
  for (const match of matches) {
    const player = match.players.find(entry => entry.player.id === playerId)
    if (player?.shots == null || player.hits == null) continue
    shots += player.shots
    hits += player.hits
    coveredMaps++
  }
  return { value: reportRatio(hits, shots), coveredMaps }
}
