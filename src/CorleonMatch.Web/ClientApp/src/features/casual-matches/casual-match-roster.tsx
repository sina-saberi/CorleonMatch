import { deathmatchKind } from './casual-match-labels'
import { reconcileCasualRoster } from './casual-roster-data'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import type { CasualMatchDetail } from '@/api/generated/models'
import { getGetCasualMatchQueryKey, getGetCasualMatchesQueryKey, useSetCasualMatchRoster } from '@/api/generated/casual-matches/casual-matches'
import { getGetTournamentAgentStatusQueryKey } from '@/api/generated/tournament-operations/tournament-operations'
import { useGetTournamentPlayerCatalog } from '@/api/generated/tournament-administration/tournament-administration'
import { MatchTeams } from '@/components/organisms/match-teams'
import { ParticipantSelectionDialog } from '@/components/organisms/participant-selection-dialog'
import { ParticipantRemovalDialog } from '@/components/molecules/participant-removal-dialog'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { rankPlayers } from '@/features/reports/report-data'
import { ratingsForBalance, type TeamAssignments } from '@/lib/team-balance'

type Props = { match: CasualMatchDetail; disabled: boolean; onBusyChange: (busy: boolean) => void }

export function CasualMatchRoster({ match, disabled, onBusyChange }: Props) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const history = useHistoricalReports()
  const individual = match.kind === deathmatchKind && match.configuration.freeForAll
  const canEdit = match.status === 'Upcoming' && match.canManage && !match.archived
  const catalog = useGetTournamentPlayerCatalog({ query: { enabled: canEdit } })
  const [selected, setSelected] = useState<string | null>(null)
  const teams: TeamAssignments = [match.players.filter(player => player.team === 'Alpha').map(player => player.userId), match.players.filter(player => player.team === 'Bravo').map(player => player.userId)]
  const mutation = useSetCasualMatchRoster({ mutation: {
    retry: false,
    onSettled: async () => {
      await Promise.all([
        cache.invalidateQueries({ queryKey: getGetCasualMatchQueryKey(match.id) }),
        cache.invalidateQueries({ queryKey: getGetCasualMatchesQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentAgentStatusQueryKey(match.id) }),
      ])
    },
    onSuccess: () => setSelected(null),
  } })
  useEffect(() => { onBusyChange(mutation.isPending) }, [mutation.isPending, onBusyChange])
  const busy = disabled || mutation.isPending
  const ratings = new Map(rankPlayers(history.data ?? []).flatMap(player => player.rating == null ? [] : [[player.player.id, player.rating] as const]))
  const balance = ratingsForBalance(teams.flat(), ratings)
  const assigned = new Set(teams.flat())
  const bots = match.players.filter(player => player.isBot).map(player => player.userId)
  const available = Math.max(0, Number(match.capacity) - match.players.length)

  function request(next: TeamAssignments) {
    return { id: match.id, data: { id: match.id, expectedVersion: match.version, alpha: next[0], bravo: next[1] } }
  }

  function update(next: TeamAssignments) {
    return mutation.mutateAsync(request(next))
  }

  function assignment(ids: string[], replaceBots: boolean) {
    return reconcileCasualRoster(teams, bots, ids, replaceBots)
  }

  function validate(ids: string[], bots: boolean) {
    const next = assignment(ids, bots)
    return next.some(team => team.length === 0) ? t('casualMatches.choosePlayers') : null
  }

  const selectedPlayer = match.players.find(player => player.userId === selected)
  const canRemove = !!selectedPlayer && (individual ? match.players.length > 2 : teams.some(team => team.includes(selectedPlayer.userId) && team.length > 1))

  return <>
    <MatchTeams individual={individual} teams={teams} capacity={Number(match.capacity)} canEdit={canEdit} pending={busy} failed={mutation.isError} removing={mutation.isPending}
      players={match.players.map(player => ({ id: player.userId, name: player.name, isBot: player.isBot, removable: individual ? match.players.length > 2 : teams.some(team => team.includes(player.userId) && team.length > 1) }))}
      balance={{ ...balance, available: history.isSuccess, loading: history.isPending && history.isFetching, failed: history.isError }}
      onTeamsChange={next => mutation.mutate(request(next))}
      onRemove={canEdit ? id => { mutation.reset(); setSelected(id) } : undefined}
      actions={<>
        <ParticipantSelectionDialog kind="bots" players={catalog.data?.filter(player => player.isBot) ?? []} existing={bots}
          available={available + bots.length} disabled={busy} pending={mutation.isPending} loading={catalog.isPending} failed={catalog.isError}
          validate={ids => validate(ids, true)} onSave={ids => update(assignment(ids, true))} />
        <ParticipantSelectionDialog kind="players" players={catalog.data?.filter(player => !player.isBot && !assigned.has(player.id)) ?? []}
          available={available} disabled={busy} pending={mutation.isPending} loading={catalog.isPending} failed={catalog.isError}
          validate={ids => validate(ids, false)} onSave={ids => update(assignment(ids, false))} />
      </>} />
    <ParticipantRemovalDialog description={t('casualMatches.removeConfirm')} name={selectedPlayer?.name} open={selected !== null} pending={mutation.isPending}
      allowed={canEdit && !disabled && canRemove} failed={mutation.isError}
      onOpenChange={open => { if (!open) setSelected(null) }}
      onConfirm={() => { if (canEdit && canRemove && selected) { const remaining = teams.flat().filter(id => id !== selected); const next: TeamAssignments = individual ? [remaining.filter((_, i) => i % 2 === 0), remaining.filter((_, i) => i % 2 === 1)] : [teams[0].filter(id => id !== selected), teams[1].filter(id => id !== selected)]; mutation.mutate(request(next)) } }} />
  </>
}
