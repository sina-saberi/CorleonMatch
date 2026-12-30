import type { QueryClient } from '@tanstack/react-query'
import { getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetAuditLogsQueryKey } from '@/api/generated/audit-logs/audit-logs'
import { getGetCasualMatchesQueryKey } from '@/api/generated/casual-matches/casual-matches'
import { getGetDashboardQueryKey } from '@/api/generated/dashboard/dashboard'
import { getGetHistoricalResultsQueryKey } from '@/api/generated/reports/reports'
import { getGetArchivedSessionsQueryKey } from '@/api/generated/session-archive/session-archive'
import { getGetTournamentCatalogQueryKey, getGetTournamentPlayerCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'

const visibilityKeys = [
  getGetTournamentCatalogQueryKey(), getGetCasualMatchesQueryKey(), getGetAgentTournamentsQueryKey(),
  getGetTournamentPlayerCatalogQueryKey(), getGetDashboardQueryKey(), getGetHistoricalResultsQueryKey(),
  getGetArchivedSessionsQueryKey(), getGetAuditLogsQueryKey(),
]

export async function refreshSessionVisibility(cache: QueryClient) {
  // Clear the previous totals and any open replay before fetching the new visibility scope.
  await cache.resetQueries({
    predicate: ({ queryKey: [path] }) => typeof path === 'string' &&
      (visibilityKeys.some(key => key[0] === path) ||
        path.startsWith('/api/players/') || path.startsWith('/api/matches/') ||
        path.startsWith('/api/tournaments/') || path.startsWith('/api/agent/tournaments/')),
  })
}
