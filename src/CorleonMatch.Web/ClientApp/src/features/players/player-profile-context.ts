import { useOutletContext } from 'react-router-dom'
import type { PlayerProfile } from '@/api/generated/models'
import type { rankPlayers } from '@/features/reports/report-data'

export type PlayerProfileContext = {
  player: PlayerProfile
  career?: ReturnType<typeof rankPlayers>[number]
  reportsAvailable: boolean
  self: boolean
  administrator: boolean
}
export function usePlayerProfile() { return useOutletContext<PlayerProfileContext>() }
