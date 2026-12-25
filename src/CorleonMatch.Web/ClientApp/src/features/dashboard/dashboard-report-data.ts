import { useSession } from '@/features/auth/auth-queries'
import { useHistoricalReports } from '@/features/reports/report-queries'
import type { ReportMatch } from '@/features/reports/report-data'
import { rankPlayers } from '@/features/reports/report-data'
import { recentEvidenceDay } from '@/lib/date-time'

export function usePersonalReports() {
  const query = useHistoricalReports()
  const { user } = useSession()
  const matches = (query.data ?? []).flatMap(m => {
    const player = m.players.find(p => p.player.id === user?.id)
    return player ? [{ ...m, players: [player] }] : []
  })
  const winRate = query.isSuccess && matches.length ? matches.reduce((sum,m) => sum + m.players[0].wins,0)/matches.length : null
  return { query, matches, winRate }
}

export function personalPerformance(matches: ReportMatch[]) {
  const days = new Map<string, { date:string; matches:number; wins:number }>()
  for (const match of matches) {
    const date = recentEvidenceDay(match.date,30)
    if (!date) continue
    const row = days.get(date) ?? { date, matches:0, wins:0 }
    row.matches++
    row.wins += match.players[0].wins
    days.set(date,row)
  }
  return [...days.values()].sort((a,b) => a.date.localeCompare(b.date)).map(row => ({ ...row, winRate:100*row.wins/row.matches }))
}

// Reuse the global performance ranking, including shared ranks.
export function ratingLeaderboard(matches: ReportMatch[]) {
  return rankPlayers(matches).filter(p => p.rank != null).map(p => ({ ...p, rank: p.rank! }))
}

export const skillAxes = ['adr','headshots','opening','clutchRate','accuracy'] as const
export function skillComparison(matches: ReportMatch[], userId: string | undefined) {
  const players = rankPlayers(matches)
  const self = players.find(p => p.player.id === userId)
  return skillAxes.flatMap(skill => {
    const values = players.flatMap(p => p[skill] == null ? [] : [p[skill]!])
    const best = Math.max(...values)
    if (self?.[skill] == null || !values.length) return []
    return [{ skill, self: best > 0 ? 100*self[skill]!/best : 0, average: best > 0 ? 100*values.reduce((a,b)=>a+b,0)/values.length/best : 0 }]
  })
}
