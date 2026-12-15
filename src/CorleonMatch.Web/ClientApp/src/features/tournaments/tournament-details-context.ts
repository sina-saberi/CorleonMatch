import type { AgentTournamentDetail } from '@/api/generated/models'
import { useOutletContext } from 'react-router-dom'
import type { TournamentPreview } from './tournament-preview-data'
import type { TournamentCreateValues } from './tournament-create-schema'

export type TournamentDetailsContext = {
  tournament: TournamentPreview
  config: TournamentCreateValues
  upcoming: boolean
  completed: boolean
  players: string[]
  detail: AgentTournamentDetail
  readyCount: number
}

export function useTournamentDetails() {
  return useOutletContext<TournamentDetailsContext>()
}
