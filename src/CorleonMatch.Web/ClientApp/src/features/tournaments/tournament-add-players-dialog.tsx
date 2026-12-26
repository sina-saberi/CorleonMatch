import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { UserRoundPlus } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetDashboardQueryKey } from '@/api/generated/dashboard/dashboard'
import type { AgentTournamentDetail } from '@/api/generated/models'
import { getGetTournamentCatalogQueryKey, useGetTournamentPlayerCatalog } from '@/api/generated/tournament-administration/tournament-administration'
import { registerTournamentPlayers } from '@/api/generated/tournament-participants/tournament-participants'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { ApiError } from '@/lib/api'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { TournamentPickerDialog } from './tournament-picker-dialog'

export function TournamentAddPlayersDialog({ detail, disabled }: { detail: AgentTournamentDetail; disabled: boolean }) {
  const { t, i18n } = useTranslation()
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const [selected, setSelected] = useState<string[]>([])
  const cache = useQueryClient()
  const id = detail.tournament.id
  const catalog = useGetTournamentPlayerCatalog({ query: { enabled: open } })
  const assigned = new Set(detail.roster.map(player => player.userId))
  const registered = new Set(detail.participants.map(player => player.userId))
  const candidates = catalog.data?.filter(player => !player.isBot && !assigned.has(player.id)) ?? []
  const eligibleIds = new Set(candidates.map(player => player.id))
  const selectedIds = selected.filter(playerId => eligibleIds.has(playerId))
  const newPlayers = selectedIds.filter(playerId => !registered.has(playerId)).length
  const available = Math.max(0, Number(detail.capacity) - Number(detail.participantCount))
  const searchText = search.trim().toLocaleLowerCase(i18n.resolvedLanguage)
  const filtered = candidates.filter(player => player.displayName.toLocaleLowerCase(i18n.resolvedLanguage).includes(searchText))
  const count = (value: number) => formatNumber(value, resolveLanguage(i18n.resolvedLanguage))
  const mutation = useMutation({
    mutationFn: (playerIds: string[]) => registerTournamentPlayers(id, { id, expectedVersion: detail.tournament.version, playerIds }),
    onSuccess: async () => {
      await Promise.all([
        cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) }),
        cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetDashboardQueryKey() }),
      ])
      setOpen(false)
    },
    onError: async error => {
      if (error instanceof ApiError && error.status === 409)
        await cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) })
    },
  })

  function changeOpen(next: boolean) {
    if (mutation.isPending) return
    setOpen(next)
    setSearch('')
    setSelected([])
    mutation.reset()
  }

  const title = t('tournamentTeams.addPlayers')
  const trigger = <Button type="button" size="sm" variant="outline" disabled={disabled}><UserRoundPlus />{title}</Button>
  return <TournamentPickerDialog trigger={trigger} title={title} description={t('tournamentTeams.addPlayersHint')} open={open} onOpenChange={changeOpen}>
    <div className="flex min-h-0 flex-col gap-3">
      <Input type="search" value={search} onChange={event => setSearch(event.target.value)} placeholder={t('players.search')} aria-label={t('players.search')} />
      <div className="flex max-h-[42dvh] flex-col gap-2 overflow-y-auto overscroll-contain [scrollbar-width:thin]">
        {catalog.isPending && <ContentState mode="loading" message={t('common.loading')} />}
        {catalog.isError && <ContentState mode="error" message={t('common.connectionError')} />}
        {catalog.isSuccess && filtered.length === 0 && <ContentState mode="empty" message={t('participantPicker.noPlayers')} />}
        {filtered.map(player => {
          const checked = selectedIds.includes(player.id)
          const alreadyRegistered = registered.has(player.id)
          return <label key={player.id} className="flex min-h-12 items-center gap-3 rounded-lg border bg-background/20 p-3 text-start has-checked:border-primary/50 has-checked:bg-primary/5 has-disabled:opacity-60">
            <input type="checkbox" className="size-4 shrink-0 accent-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
              checked={checked} disabled={mutation.isPending || (!checked && !alreadyRegistered && newPlayers >= available)}
              onChange={event => {
                const next = event.target.checked
                setSelected(previous => next ? [...previous, player.id] : previous.filter(playerId => playerId !== player.id))
              }} />
            <PlayerAvatar name={player.displayName} src={player.avatarUrl ?? undefined} />
            <span className="min-w-0 flex-1 truncate"><bdi dir="auto">{player.displayName}</bdi></span>
          </label>
        })}
      </div>
      <p className="text-sm text-muted-foreground tabular-nums">{t('tournamentTeams.playerSlots', { available: count(available), selected: count(selectedIds.length) })}</p>
      {mutation.isError && <p role="alert" className="text-sm text-destructive">{t('tournamentTeams.addPlayersError')}</p>}
      <div className="flex flex-wrap justify-end gap-2">
        <Button type="button" variant="outline" disabled={mutation.isPending} onClick={() => changeOpen(false)}>{t('common.close')}</Button>
        <Button type="button" disabled={disabled || !catalog.isSuccess || mutation.isPending || selectedIds.length === 0 || newPlayers > available}
          onClick={() => mutation.mutate(selectedIds)}>{title}</Button>
      </div>
    </div>
  </TournamentPickerDialog>
}
