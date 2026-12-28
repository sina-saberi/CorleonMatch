import { MatchOverview } from '@/components/organisms/match-overview'

import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { TournamentTeamsPage } from './tournament-teams-page'
import { useTournamentDetails } from './tournament-details-context'


import { TournamentMapOrder } from './tournament-matches-page'


import { ParticipantRemovalDialog } from '@/components/molecules/participant-removal-dialog'
import { useSession } from '@/features/auth/auth-queries'
import { withdrawTournamentParticipant } from '@/api/generated/tournament-participants/tournament-participants'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetTournamentCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetTournamentAgentStatusQueryKey } from '@/api/generated/tournament-operations/tournament-operations'
import type { TournamentParticipantView } from '@/api/generated/models'


export function TournamentOverviewPage() {
  const { tournament, upcoming, detail } = useTournamentDetails()
  const { user } = useSession()
  const cache = useQueryClient()
  const [selected, setSelected] = useState<TournamentParticipantView | null>(null)
  const canRemove = !!user?.grantedPermissions?.includes('tournaments.manage.all') && !detail.isArchived &&
    (upcoming || detail.run?.phase === 'Warmup')
  const withdraw = useMutation({
    mutationFn: (playerId: string) => withdrawTournamentParticipant(tournament.id, {
      id: tournament.id, expectedVersion: detail.tournament.version, userId: playerId,
    }),
    onSuccess: async () => {
      setSelected(null)
      await Promise.all([
        cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(tournament.id) }),
        cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentAgentStatusQueryKey(tournament.id) }),
      ])
    },
  })
  return <MatchOverview maps={<TournamentMapOrder />}>
      <TournamentTeamsPage canRemove={canRemove} removing={withdraw.isPending} onRemove={player => { withdraw.reset(); setSelected(player) }} />
      <ParticipantRemovalDialog name={selected?.displayName} open={selected !== null} pending={withdraw.isPending} allowed={canRemove && !!selected} failed={withdraw.isError}
        onOpenChange={open => { if (!open) setSelected(null) }} onConfirm={() => { if (selected) withdraw.mutate(selected.userId) }} />
    </MatchOverview>
}
