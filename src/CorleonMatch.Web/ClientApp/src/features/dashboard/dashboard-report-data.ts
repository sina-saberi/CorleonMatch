import { useSession } from '@/features/auth/auth-queries'
import { useHistoricalReports } from '@/features/reports/report-queries'
import type { ReportMatch } from '@/features/reports/report-data'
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
