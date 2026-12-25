import { useQuery } from '@tanstack/react-query'

export interface LivePlayerSnapshot {
  tournamentId: string
  runId: string
  mapIndex: number
  roundSerial: number
  snapshotTick: number
  players: { playerId: string; alive: boolean }[]
}

export const livePlayersKey = (id: string) => ['live-players', id.toLowerCase()] as const

export function useLivePlayers(id: string) {
  return useQuery<LivePlayerSnapshot | null>({
    queryKey: livePlayersKey(id),
    queryFn: async () => null,
    enabled: false,
    staleTime: Infinity,
  }).data ?? null
}