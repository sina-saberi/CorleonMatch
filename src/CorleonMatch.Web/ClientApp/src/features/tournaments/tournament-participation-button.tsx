import { useSession } from '@/features/auth/auth-queries'
import { useTranslation } from 'react-i18next'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Check, X } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { changeMyParticipation } from '@/api/generated/tournament-participants/tournament-participants'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetTournamentCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import type { AgentTournamentDetail } from '@/api/generated/models'

export function TournamentParticipationButton({ detail }: { detail: AgentTournamentDetail }) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const { user } = useSession()
  const id = detail.tournament.id
  const mutation = useMutation({
    mutationFn: (action: string) => changeMyParticipation(id, { id, expectedVersion: detail.tournament.version, action }),
    onSuccess: async () => {
      await Promise.all([
        cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) }),
        cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() }),
      ])
    },
    onError: () => cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) }),
  })
  if (!user?.grantedPermissions?.includes('tournaments.participate') || detail.isArchived || detail.tournament.status !== 'Upcoming') return null
  const registered = detail.myParticipationStatus === 'Registered'
  const ready = detail.myParticipationStatus === 'Ready'
  const full = !registered && !ready && Number(detail.participantCount) >= Number(detail.capacity)
  const action = ready ? 'notReady' : 'ready'
  const Icon = ready ? X : Check
  return <>
    <Button size="sm" type="button" disabled={mutation.isPending || full} onClick={() => mutation.mutate(action)}>
      <Icon />{t(full ? 'tournamentParticipation.full' : ready ? 'tournamentParticipation.notReady' : 'tournamentParticipation.ready')}
    </Button>
    {mutation.isError && <span role="alert" className="text-xs text-destructive">{t('tournamentParticipation.failed')}</span>}
  </>
}
