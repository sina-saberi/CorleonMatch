import { useMutation, useQueryClient } from '@tanstack/react-query'
import { executeTournamentOperation, useGetTournamentAgentStatus } from '@/api/generated/tournament-operations/tournament-operations'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetTournamentCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetTournamentResultsQueryKey } from '@/api/generated/tournament-results/tournament-results'
import type { AgentTournamentDetail } from '@/api/generated/models'

export function useTournamentOperations(detail: AgentTournamentDetail) {
  const id = detail.tournament.id
  const cache = useQueryClient()
  const status = useGetTournamentAgentStatus(id, { query: {
    enabled: detail.tournament.canManage, refetchInterval: 5000,
  } })
  const mutation = useMutation({
    mutationFn: (action: string) => executeTournamentOperation(id, {
      tournamentId: id, expectedVersion: detail.tournament.version, action,
    }),
    retry: false,
    onSettled: async () => {
      await Promise.all([
        cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) }),
        cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentResultsQueryKey(id) }),
      ])
    },
  })
  const phase = detail.run?.phase
  const mapIndex = Number(detail.run?.mapIndex ?? 0)
  const map = [...detail.maps].sort((a,b) => Number(a.order) - Number(b.order))[mapIndex]
  const warmupRequired = detail.warmup.enabled && map?.warmupEnabled && (mapIndex === 0 || detail.warmup.beforeEveryMap)
  const action = !detail.run || phase === 'Prepared' ? warmupRequired ? 'warmup' : 'start'
    : phase === 'Live' ? 'pause' : phase === 'Paused' ? 'resume'
    : phase === 'Interrupted' ? 'recover' : phase === 'Warmup' ? 'start' : undefined
  const code = mutation.isError ? 'OperationUnconfirmed'
    : mutation.data && !mutation.data.succeeded ? mutation.data.code
    : status.isError ? 'AgentOffline' : status.data?.code
  return { status, mutation, action, code }
}
