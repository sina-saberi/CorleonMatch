export type TournamentStatus = 'upcoming' | 'ongoing' | 'completed' | 'cancelled' | 'aborted'

export type TournamentPreview = {
  id: string
  name: string
  status: TournamentStatus
  date: string
  players: number
  capacity: number
  maps: string[]
  image: string
  mapProgressAvailable?: boolean
  matchEvidenceAvailable?: boolean
  completedMatches: number
  winner?: string
  archived?: boolean
}

// Empty by default. Tournament data comes from the authenticated backend catalog.
export const tournamentPreviews: TournamentPreview[] = []
