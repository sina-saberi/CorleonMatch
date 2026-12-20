import { useEffect, useState } from 'react'
import { Plus } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { PlayerCatalogItem } from '@/api/generated/models'
import { BotBadge } from '@/components/atoms/bot-badge'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { BottomSheet } from '@/components/molecules/bottom-sheet'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'

type Props = {
  players: PlayerCatalogItem[]
  teams: Record<string, string>
  side: 'Alpha' | 'Bravo'
  onChange: (teams: Record<string, string>) => void
}

export function TournamentParticipantPicker({ players, teams, side, onChange }: Props) {
  const { t, i18n } = useTranslation()
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const [mobile, setMobile] = useState(() => typeof window !== 'undefined' && !window.matchMedia('(min-width: 40rem)').matches)
  useEffect(() => {
    const desktop = window.matchMedia('(min-width: 40rem)')
    const update = () => setMobile(!desktop.matches)
    desktop.addEventListener('change', update)
    return () => desktop.removeEventListener('change', update)
  }, [])

  const title = t('participantPicker.title', { team: t(side === 'Alpha' ? 'operations.alpha' : 'operations.bravo') })
  const changeOpen = (value: boolean) => { setOpen(value); if (!value) setSearch('') }
  const trigger = <Button type="button" variant="outline" size="sm"><Plus />{t('operations.addParticipant')}</Button>
  const filtered = players.filter(player => player.displayName.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))
  const content = <div dir={i18n.dir()} className="flex min-h-0 flex-col gap-3">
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
      {filtered.length === 0 && <p className="p-3 text-sm text-muted-foreground" role="status">{t('participantPicker.noPlayers')}</p>}
    </div>
    <Button type="button" variant="outline" onClick={() => changeOpen(false)}>{t('common.close')}</Button>
  </div>

  if (mobile) return <BottomSheet trigger={trigger} title={title} open={open} onOpenChange={changeOpen}>
    <p dir={i18n.dir()} className="mb-3 text-start text-sm text-muted-foreground">{t('participantPicker.hint')}</p>
    {content}
  </BottomSheet>

  return <Dialog open={open} onOpenChange={changeOpen}>
    <DialogTrigger asChild>{trigger}</DialogTrigger>
    <DialogContent dir={i18n.dir()} showCloseButton={false} className="max-h-[85dvh] overflow-hidden sm:max-w-lg">
      <DialogHeader>
        <DialogTitle className="text-start">{title}</DialogTitle>
        <DialogDescription className="text-start">{t('participantPicker.hint')}</DialogDescription>
      </DialogHeader>
      {content}
    </DialogContent>
  </Dialog>
}
