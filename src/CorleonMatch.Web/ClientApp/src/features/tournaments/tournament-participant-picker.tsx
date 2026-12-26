import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { Plus } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { PlayerCatalogItem } from '@/api/generated/models'
import { BotBadge } from '@/components/atoms/bot-badge'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { TournamentPickerDialog } from './tournament-picker-dialog'

type Props = {
  players: PlayerCatalogItem[]
  teams: Record<string, string>
  side: 'Alpha' | 'Bravo'
  onChange: (teams: Record<string, string>) => void
}

export function TournamentParticipantPicker({ players, teams, side, onChange }: Props) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')

  const title = t('participantPicker.title', { team: t(side === 'Alpha' ? 'operations.alpha' : 'operations.bravo') })
  const changeOpen = (value: boolean) => { setOpen(value); if (!value) setSearch('') }
  const trigger = <Button type="button" variant="outline" size="sm"><Plus />{t('operations.addParticipant')}</Button>
  const filtered = players.filter(player => player.displayName.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))
  return <TournamentPickerDialog trigger={trigger} title={title} description={t('participantPicker.hint')} open={open} onOpenChange={changeOpen}>
    <div className="flex min-h-0 flex-col gap-3">
    <Input value={search} onChange={event => setSearch(event.target.value)} placeholder={t('players.search')} aria-label={t('players.search')} />
    <div className="flex max-h-[50dvh] min-h-0 flex-col gap-2 overflow-y-auto overscroll-contain [scrollbar-color:var(--border)_var(--popover)] [scrollbar-width:thin]">
      {filtered.map(player => {
        const assigned = teams[player.id]
        const otherTeam = !!assigned && assigned !== side
        return <label key={player.id} className="flex min-h-12 cursor-pointer items-center gap-3 rounded-lg border bg-background/20 p-3 text-start has-checked:border-primary/50 has-checked:bg-primary/5 has-disabled:cursor-not-allowed has-disabled:opacity-60">
          <input type="checkbox" checked={assigned === side} disabled={otherTeam} className="size-4 shrink-0 accent-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
            onChange={event => onChange({ ...teams, [player.id]: event.target.checked ? side : '' })} />
          <PlayerAvatar name={player.displayName} src={player.avatarUrl ?? undefined} />
          <span className="min-w-0 flex-1 truncate"><bdi dir="auto">{player.displayName}</bdi></span>
          {player.isBot && <BotBadge />}
          {otherTeam && <span className="shrink-0 text-xs text-muted-foreground">{t(assigned === 'Alpha' ? 'operations.alpha' : 'operations.bravo')}</span>}
        </label>
      })}
      {filtered.length === 0 && <ContentState mode="empty" message={t('participantPicker.noPlayers')} />}
    </div>
    <Button type="button" variant="outline" onClick={() => changeOpen(false)}>{t('common.close')}</Button>
    </div>
  </TournamentPickerDialog>
}
