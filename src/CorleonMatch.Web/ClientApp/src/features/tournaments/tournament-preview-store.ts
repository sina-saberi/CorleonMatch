import { create } from 'zustand'
import moment from 'moment'
import { tournamentPreviews, type TournamentPreview } from './tournament-preview-data'
import { mapCatalog, weaponCatalog } from '@/constants/game-catalog'
import type { TournamentCreateValues } from './tournament-create-schema'
import { initialTeams, balanceTeams, swapPlayers, type TeamAssignments } from './tournament-team-balance'
import { previewPlayers } from '@/features/players/player-preview-data'

export function previewConfiguration(tournament: TournamentPreview): TournamentCreateValues {
  const maps = tournament.maps.map(name => mapCatalog.find(map => map.name === name)?.id).filter((id): id is string => !!id)
  const date = moment(tournament.date).locale('en')
  return {
    name: tournament.name, description: '', date: date.format('YYYY-MM-DD'), time: date.format('HH:mm'),
    maps, rounds: 16, switchAfter: 8, capacity: tournament.capacity,
    roundTime: 180, buyTime: 30, freezeTime: 5, bombTime: 35, startMoney: 800, friendlyFire: true,
    warmup: { enabled: true, beforeEveryMap: true, maps: [...maps], friendlyFire: false, allowedWeapons: weaponCatalog.filter(weapon => weapon.category === 'pistols').map(weapon => weapon.id) },
    restrictedWeapons: ['g3sg1'],
  }
}

export type TournamentAction = 'cancel' | 'abort' | 'archive' | 'restore'

export function canApplyAction(tournament: TournamentPreview, action: TournamentAction) {
  if (action === 'restore') return !!tournament.archived
  if (tournament.archived) return false
  if (action === 'archive') return tournament.status !== 'ongoing'
  return action === 'cancel' ? tournament.status === 'upcoming' : tournament.status === 'ongoing'
}

type PreviewState = {
  tournaments: TournamentPreview[]
  configurations: Record<string, TournamentCreateValues>
  updateConfiguration: (id: string, values: TournamentCreateValues) => void
  applyAction: (id: string, action: TournamentAction) => void
  teams: Record<string, TeamAssignments>
  swapTeamPlayers: (id: string, first: string, second: string) => void
  autoBalance: (id: string) => void
}

// Empty local presentation state; no sample tournaments, database writes or game-server mutations.
export const useTournamentPreviewStore = create<PreviewState>(set => ({
  tournaments: tournamentPreviews,
  teams: Object.fromEntries(tournamentPreviews.map(item => [item.id, initialTeams(previewPlayers.slice(0, item.players).map(player => player.name))])),
  swapTeamPlayers: (id, first, second) => set(state => {
    const tournament = state.tournaments.find(item => item.id === id)
    if (!tournament || tournament.archived || tournament.status !== 'upcoming' || !state.teams[id]) return state
    return { teams: { ...state.teams, [id]: swapPlayers(state.teams[id], first, second) } }
  }),
  autoBalance: id => set(state => {
    const tournament = state.tournaments.find(item => item.id === id)
    if (!tournament || tournament.archived || tournament.status !== 'upcoming' || !state.teams[id]) return state
    return { teams: { ...state.teams, [id]: balanceTeams(state.teams[id].flat()) } }
  }),
  configurations: Object.fromEntries(tournamentPreviews.map(item => [item.id, previewConfiguration(item)])),
  applyAction: (id, action) => set(state => ({ tournaments: state.tournaments.map(item => {
    if (item.id !== id || !canApplyAction(item, action)) return item
    if (action === 'archive' || action === 'restore') return { ...item, archived: action === 'archive' }
    return { ...item, status: action === 'cancel' ? 'cancelled' : 'aborted' }
  }) })),
  updateConfiguration: (id, values) => set(state => {
    const tournament = state.tournaments.find(item => item.id === id)
    if (!tournament || tournament.archived || tournament.status !== 'upcoming') return state
    return {
      configurations: { ...state.configurations, [id]: values },
      tournaments: state.tournaments.map(item => item.id !== id ? item : {
        ...item, name: values.name, date: moment(values.date + ' ' + values.time, 'YYYY-MM-DD HH:mm', true).toISOString(),
        capacity: values.capacity, maps: values.maps.map(mapId => mapCatalog.find(map => map.id === mapId)?.name ?? mapId),
        image: mapCatalog.find(map => map.id === values.maps[0])?.image ?? item.image,
      }),
    }
  }),
}))
