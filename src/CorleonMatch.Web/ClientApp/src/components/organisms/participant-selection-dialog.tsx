import { useState } from 'react'
import { Bot, UserRoundPlus } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { PlayerCatalogItem } from '@/api/generated/models'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { ParticipantPickerDialog } from '@/components/molecules/participant-picker-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { ContentState } from '@/components/organisms/content-state'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

type Props = {
  kind: 'players' | 'bots'
  players: PlayerCatalogItem[]
  existing?: string[]
  registered?: string[]
  available: number
  disabled: boolean
  loading: boolean
  failed: boolean
  pending: boolean
  onSave: (ids: string[]) => Promise<unknown>
  validate?: (ids: string[]) => string | null
}

export function ParticipantSelectionDialog({ kind, players, existing = [], registered = [], available, disabled, loading, failed, pending, onSave, validate }: Props) {
  const { t, i18n } = useTranslation()
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const [selected, setSelected] = useState<string[]>([])
  const [saveError, setSaveError] = useState(false)
  const bots = kind === 'bots'
  const title = t(bots ? 'tournamentTeams.addBots' : 'tournamentTeams.addPlayers')
  const candidates = new Set(players.map(player => player.id))
  const selectedIds = selected.filter(id => candidates.has(id))
  const added = selectedIds.filter(id => !registered.includes(id)).length
  const usedSlots = bots ? selectedIds.length : added
  const changed = bots ? selectedIds.length !== existing.length || selectedIds.some(id => !existing.includes(id)) : selectedIds.length > 0
  const validation = validate?.(selectedIds)
  const number = (value: number) => formatNumber(value, resolveLanguage(i18n.resolvedLanguage))
  const filtered = players.filter(player => player.displayName.toLocaleLowerCase(i18n.resolvedLanguage).includes(search.trim().toLocaleLowerCase(i18n.resolvedLanguage)))

  function changeOpen(next: boolean) {
    if (pending) return
    setOpen(next)
    setSearch('')
    setSelected(next && bots ? existing : [])
    setSaveError(false)
  }

  async function save() {
    if (disabled || pending || loading || failed || !changed || usedSlots > available || validation) return
    setSaveError(false)
    try {
      await onSave(selectedIds)
      setOpen(false)
    } catch {
      setSaveError(true)
    }
  }

  const trigger = <Button type="button" size="sm" variant="outline" disabled={disabled}>{bots ? <Bot /> : <UserRoundPlus />}{title}</Button>
  return <ParticipantPickerDialog trigger={trigger} title={title}
    description={bots ? t('tournamentTeams.botInstructions', { capacityText: number(available) }) : t('tournamentTeams.addPlayersHint')}
    open={open} onOpenChange={changeOpen}>
    <div className="flex min-h-0 flex-col gap-3">
      {!bots && <Input type="search" value={search} onChange={event => setSearch(event.target.value)} placeholder={t('players.search')} aria-label={t('players.search')} />}
      <div className="flex max-h-[42dvh] flex-col gap-2 overflow-y-auto overscroll-contain [scrollbar-width:thin]">
        {loading && <ContentState mode="loading" message={t('common.loading')} />}
        {failed && <ContentState mode="error" message={t('common.connectionError')} />}
        {!loading && !failed && filtered.length === 0 && <ContentState mode="empty" message={t(bots ? 'tournamentTeams.noBots' : 'participantPicker.noPlayers')} />}
        {filtered.map(player => {
          const checked = selectedIds.includes(player.id)
          return <label key={player.id} className="flex min-h-12 items-center gap-3 rounded-lg border bg-background/20 p-3 text-start has-checked:border-primary/50 has-checked:bg-primary/5 has-disabled:opacity-60">
            <input type="checkbox" className="size-4 shrink-0 accent-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
              checked={checked} disabled={disabled || pending || (!checked && (bots || !registered.includes(player.id)) && usedSlots >= available)}
              onChange={event => { const checked = event.target.checked; setSelected(previous => checked ? [...previous, player.id] : previous.filter(id => id !== player.id)) }} />
            {!bots && <PlayerAvatar name={player.displayName} src={player.avatarUrl ?? undefined} />}
            <span className="min-w-0 flex-1 truncate"><bdi dir="auto">{player.displayName}</bdi></span>
            {bots && <span className="text-xs text-muted-foreground">{t('operations.bot')}</span>}
          </label>
        })}
      </div>
      <p className="text-sm text-muted-foreground tabular-nums">{bots ? t('tournamentTeams.botSelectionCount', { selected: number(selectedIds.length), capacityText: number(available) }) : t('tournamentTeams.playerSlots', { available: number(available), selected: number(selectedIds.length) })}</p>
      {validation && <p role="status" className="text-sm text-muted-foreground">{validation}</p>}
      {usedSlots > available && <p role="alert" className="text-sm text-destructive">{t('tournamentTeams.botCapacityError')}</p>}
      {saveError && <p role="alert" className="text-sm text-destructive">{t(bots ? 'tournamentTeams.botError' : 'tournamentTeams.addPlayersError')}</p>}
      <div className="flex flex-wrap justify-end gap-2">
        <Button type="button" variant="outline" disabled={pending} onClick={() => changeOpen(false)}>{t('common.close')}</Button>
        <Button type="button" disabled={disabled || loading || failed || pending || !changed || usedSlots > available || !!validation} onClick={() => void save()}>{bots ? t('tournamentTeams.confirmBots') : title}</Button>
      </div>
    </div>
  </ParticipantPickerDialog>
}
