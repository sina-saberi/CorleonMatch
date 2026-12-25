import { BotBadge } from '@/components/atoms/bot-badge'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { useTournamentDetails } from './tournament-details-context'


import { TournamentMapOrder } from './tournament-matches-page'
import { UsersRound, X } from 'lucide-react'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { useSession } from '@/features/auth/auth-queries'
import { withdrawTournamentParticipant } from '@/api/generated/tournament-participants/tournament-participants'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetTournamentCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetTournamentAgentStatusQueryKey } from '@/api/generated/tournament-operations/tournament-operations'
import type { TournamentParticipantView } from '@/api/generated/models'


export function TournamentOverviewPage() {
  const { t, i18n } = useTranslation()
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
  return <div className="grid min-w-0 gap-3 xl:grid-cols-2">
      <TournamentMapOrder />
      <Card className="border ring-0">
        <CardHeader><CardTitle className="flex items-center gap-2"><UsersRound className="size-4 text-primary" />{t('tournamentDetails.participants')}</CardTitle></CardHeader>
        <CardContent className="flex flex-col gap-2">
          {detail.participants.map(player => <div key={player.userId} className="flex min-w-0 items-center gap-2">
            <PlayerIdentity playerId={player.userId} name={player.displayName} variant="row" className="flex-1" trailing={
              <span className={player.status === 'Ready' ? 'text-xs text-emerald-400' : 'text-xs text-muted-foreground'}>
                {player.isBot && <BotBadge className="me-2" />}
                {t(player.status === 'Ready' ? 'tournamentDetails.ready' : 'tournamentDetails.notReady')}
              </span>
            } />
            {canRemove && <Button type="button" variant="ghost" size="icon-sm" className="shrink-0"
              aria-label={t('operations.removeParticipant', { name: player.displayName })} disabled={withdraw.isPending}
              onClick={() => { withdraw.reset(); setSelected(player) }}><X /></Button>}
          </div>)}
        </CardContent>
      </Card>
      <Dialog open={selected !== null} onOpenChange={open => { if (!open && !withdraw.isPending) setSelected(null) }}>
        <DialogContent dir={i18n.dir()}>
          <DialogHeader><DialogTitle>{t('operations.removeParticipant', { name: selected?.displayName ?? '' })}</DialogTitle><DialogDescription>{t('participantWithdrawal.confirm')}</DialogDescription></DialogHeader>
          {withdraw.isError && <p role="alert" className="text-sm text-destructive">{t('participantWithdrawal.error')}</p>}
          <DialogFooter>
            <Button variant="outline" disabled={withdraw.isPending} onClick={() => setSelected(null)}>{t('common.close')}</Button>
            <Button variant="destructive" disabled={!canRemove || !selected || withdraw.isPending} onClick={() => { if (selected) withdraw.mutate(selected.userId) }}>{t('participantWithdrawal.remove')}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
}
