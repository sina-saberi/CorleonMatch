import type { QueryClient } from '@tanstack/react-query'
import { getGetCasualMatchQueryKey, getGetCasualMatchesQueryKey } from '@/api/generated/casual-matches/casual-matches'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetTournamentAgentStatusQueryKey } from '@/api/generated/tournament-operations/tournament-operations'

export async function refreshCasualMatch(cache: QueryClient, id: string) {
  await Promise.all([
    cache.invalidateQueries({ queryKey: getGetCasualMatchQueryKey(id) }),
    cache.invalidateQueries({ queryKey: getGetCasualMatchesQueryKey() }),
    cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) }),
    cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }),
    cache.invalidateQueries({ queryKey: getGetTournamentAgentStatusQueryKey(id) }),
  ])
}
