import { assets } from '@/constants/assets'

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

// Presentation-only fixtures. Replace with tournament API query results.
export const tournamentPreviews: TournamentPreview[] = [
  { id: 'cup-5', name: 'Corleon Cup #5', status: 'upcoming', date: '2026-12-09T14:30:00Z', players: 8, capacity: 10, maps: ['Dust2', 'Inferno', 'Mirage'], image: assets.tournamentBackground, completedMatches: 0 },
  { id: 'cup-4', name: 'Corleon Cup #4', status: 'ongoing', date: '2026-12-06T14:30:00Z', players: 10, capacity: 10, maps: ['Mirage', 'Dust2', 'Inferno'], image: assets.tournamentMirage, completedMatches: 1 },
  { id: 'cup-3', name: 'Corleon Cup #3', status: 'completed', date: '2026-12-02T14:30:00Z', players: 10, capacity: 10, maps: ['Dust2', 'Mirage', 'Inferno'], image: assets.tournamentBackground, completedMatches: 3, winner: 'Team Alpha' },
  { id: 'cup-2', name: 'Corleon Cup #2', status: 'completed', date: '2026-11-25T14:30:00Z', players: 10, capacity: 10, maps: ['Mirage', 'Inferno', 'Dust2'], image: assets.tournamentMirage, completedMatches: 3, winner: 'Team Bravo' },
  { id: 'cup-1', name: 'Corleon Cup #1', status: 'completed', date: '2026-11-18T14:30:00Z', players: 8, capacity: 8, maps: ['Dust2', 'Inferno', 'Mirage'], image: assets.tournamentBackground, completedMatches: 3, winner: 'Team Alpha' },
]
