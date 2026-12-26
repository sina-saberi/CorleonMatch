import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Bot } from 'lucide-react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { useGetTournamentPlayerCatalog, getGetTournamentCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { registerTournamentBots } from '@/api/generated/tournament-participants/tournament-participants'
import type { AgentTournamentDetail } from '@/api/generated/models'

export function TournamentBotsDialog({ detail, disabled }: { detail: AgentTournamentDetail; disabled: boolean }) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const [selected, setSelected] = useState<string[]>([])
  const cache = useQueryClient()
  const id = detail.tournament.id
  const catalog = useGetTournamentPlayerCatalog({ query: { enabled: open } })
  const existing = detail.participants.filter(player => player.isBot).map(player => player.userId)
  const available = Math.max(0, Number(detail.capacity) - Number(detail.participantCount) + existing.length)
  const bots = catalog.data?.filter(player => player.isBot) ?? []
  const changed = selected.length !== existing.length || selected.some(id => !existing.includes(id))
  const mutation = useMutation({
    mutationFn: () => registerTournamentBots(id, { id, expectedVersion: detail.tournament.version, botIds: selected }),
    onSuccess: async () => {
      await Promise.all([
        cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) }),
        cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }),
        cache.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() }),
      ])
      setOpen(false)
      setSelected([])
    },
  })
  function changeOpen(next: boolean) {
    if (mutation.isPending) return
    setOpen(next)
    setSelected(next ? existing : [])
    mutation.reset()
  }
  return <>
    <Button size="sm" variant="outline" disabled={disabled} onClick={() => changeOpen(true)}><Bot />{t('tournamentTeams.addBots')}</Button>
    <Dialog open={open} onOpenChange={changeOpen}>
      <DialogContent className="dark">
        <DialogHeader><DialogTitle>{t('tournamentTeams.addBots')}</DialogTitle><DialogDescription>{t('tournamentTeams.botInstructions', { count: available })}</DialogDescription></DialogHeader>
        <div className="max-h-72 min-w-0 overflow-y-auto overflow-x-hidden flex flex-col gap-2 p-1">
          {catalog.isPending ? <ContentState mode="loading" message={t('tournamentTeams.loadingBots')} /> : catalog.isError ? <ContentState mode="error" message={t('common.connectionError')} /> : bots.length === 0 ? <ContentState message={t('tournamentTeams.noBots')} /> : bots.map(bot => <label key={bot.id} className="flex shrink-0 items-center gap-3 rounded-lg border p-3 text-sm">
            <input type="checkbox" className="size-4 accent-primary" checked={selected.includes(bot.id)} disabled={mutation.isPending} onChange={event => { const checked = event.target.checked; setSelected(old => checked ? [...old, bot.id] : old.filter(value => value !== bot.id)) }} />
            <span className="flex-1">{bot.displayName}</span><span className="text-xs text-muted-foreground">{t('operations.bot')}</span>
          </label>)}
        </div>
        <p className="text-sm text-muted-foreground tabular-nums">{t('tournamentTeams.botSelectionCount', { selected: selected.length, count: available })}</p>
        {selected.length > available && <p role="alert" className="text-sm text-destructive">{t('tournamentTeams.botCapacityError')}</p>}
        {mutation.isError && <p role="alert" className="text-sm text-destructive">{t('tournamentTeams.botError')}</p>}
        <DialogFooter><Button variant="outline" disabled={mutation.isPending} onClick={() => changeOpen(false)}>{t('common.close')}</Button><Button disabled={mutation.isPending || catalog.isPending || catalog.isError || !changed || selected.length > available} onClick={() => mutation.mutate()}>{t('tournamentTeams.confirmBots')}</Button></DialogFooter>
      </DialogContent>
    </Dialog>
  </>
}
