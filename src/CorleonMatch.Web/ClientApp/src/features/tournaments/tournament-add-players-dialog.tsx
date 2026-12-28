import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { AgentTournamentDetail } from '@/api/generated/models'
import { useGetTournamentPlayerCatalog, getGetTournamentCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetTournamentAgentStatusQueryKey } from '@/api/generated/tournament-operations/tournament-operations'
import { getGetDashboardQueryKey } from '@/api/generated/dashboard/dashboard'
import { registerTournamentPlayers } from '@/api/generated/tournament-participants/tournament-participants'
import { ParticipantSelectionDialog } from '@/components/organisms/participant-selection-dialog'

export function TournamentAddPlayersDialog({ detail, disabled }: { detail: AgentTournamentDetail; disabled: boolean }) {
  const cache = useQueryClient()
  const id = detail.tournament.id
  const catalog = useGetTournamentPlayerCatalog({ query: { enabled: !disabled } })
  const existing = detail.participants.filter(player => player.isBot).map(player => player.userId)
  const assigned = new Set(detail.roster.map(player => player.userId))
  const mutation = useMutation({
    retry: false,
    mutationFn: (ids: string[]) => registerTournamentPlayers(id, { id, expectedVersion: detail.tournament.version, playerIds: ids }),
    onSettled: async () => {
      await Promise.all([
        cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) }),
        cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentAgentStatusQueryKey(id) }),
        cache.invalidateQueries({ queryKey: getGetDashboardQueryKey() }),
      ])
    },
  })
  return <ParticipantSelectionDialog kind="players" disabled={disabled} pending={mutation.isPending}
    players={catalog.data?.filter(player => !player.isBot && !assigned.has(player.id)) ?? []}
    existing={existing} registered={detail.participants.map(player => player.userId)}
    available={Math.max(0, Number(detail.capacity) - Number(detail.participantCount))}
    loading={catalog.isPending} failed={catalog.isError} onSave={ids => mutation.mutateAsync(ids)} />
}
