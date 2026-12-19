import { useOutletContext } from 'react-router-dom'
import type { PlayerProfile } from '@/api/generated/models'
import type { rankPlayers, ReportMatch } from '@/features/reports/report-data'

export type PlayerProfileContext = {
  player: PlayerProfile
  career?: ReturnType<typeof rankPlayers>[number]
  careerPlayers: ReturnType<typeof rankPlayers>
  matches: ReportMatch[]
  reportsAvailable: boolean
  reportsError: boolean
  self: boolean
  administrator: boolean
}
export function usePlayerProfile() { return useOutletContext<PlayerProfileContext>() }
