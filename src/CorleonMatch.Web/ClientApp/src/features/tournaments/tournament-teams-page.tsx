import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { TournamentParticipantView } from '@/api/generated/models'
import { MatchTeams } from '@/components/organisms/match-teams'
import { useLivePlayers } from '@/realtime/live-player-state'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { rankPlayers } from '@/features/reports/report-data'
import { ratingsForBalance, type TeamAssignments } from '@/lib/team-balance'
import { useSession } from '@/features/auth/auth-queries'
import { updateTournament } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetAgentTournamentQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { tournamentUpdateConfiguration } from './tournament-data'
import { useTournamentDetails } from './tournament-details-context'
import { TournamentBotsDialog } from './tournament-bots-dialog'
import { TournamentAddPlayersDialog } from './tournament-add-players-dialog'

export function TournamentTeamsPage({ canRemove, removing, onRemove }: { canRemove: boolean; removing: boolean; onRemove: (player: TournamentParticipantView) => void }) {
  const { user } = useSession()
  const { tournament, detail } = useTournamentDetails()
  const snapshot = useLivePlayers(tournament.id)
  const live = detail.run?.phase === 'Live' || detail.run?.phase === 'Paused'
  const observed = live && snapshot && snapshot.runId === detail.run?.id && snapshot.mapIndex === detail.run?.mapIndex
    ? new Map(snapshot.players.map(player => [player.playerId, player.alive])) : new Map<string, boolean>()
  const teams: TeamAssignments = [detail.roster.filter(player => player.team === 'Alpha').map(player => player.userId), detail.roster.filter(player => player.team === 'Bravo').map(player => player.userId)]
  const cache = useQueryClient()
  const mutation = useMutation({
    retry: false,
    mutationFn: (next: TeamAssignments) => updateTournament(tournament.id, { id: tournament.id, expectedVersion: detail.tournament.version, configuration: tournamentUpdateConfiguration(detail, next[0], next[1]) }),
    onSettled: () => cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(tournament.id) }),
  })
  const canEdit = !!user?.grantedPermissions?.includes('tournaments.manage.all') && tournament.status === 'upcoming' && !tournament.archived
  const history = useHistoricalReports()
  const playerRatings = new Map(rankPlayers(history.data ?? []).flatMap(player => player.rating == null ? [] : [[player.player.id, player.rating] as const]))
  const balance = ratingsForBalance(teams.flat(), playerRatings)

  return <MatchTeams teams={teams} capacity={tournament.capacity} canEdit={canEdit} pending={mutation.isPending} failed={mutation.isError} removing={removing} live={live} observed={observed}
    players={detail.roster.map(player => { const participant = detail.participants.find(item => item.userId === player.userId); return { id: player.userId, name: player.displayName, isBot: !!player.isBot, ready: participant ? participant.status === 'Ready' : undefined } })}
    balance={{ ...balance, available: history.isSuccess, loading: history.isPending && history.isFetching, failed: history.isError }}
    actions={<><TournamentBotsDialog detail={detail} disabled={mutation.isPending || removing} /><TournamentAddPlayersDialog detail={detail} disabled={mutation.isPending || removing} /></>}
    onTeamsChange={next => mutation.mutate(next)}
    onRemove={canRemove ? id => { const participant = detail.participants.find(player => player.userId === id); if (participant) onRemove(participant) } : undefined} />
}
