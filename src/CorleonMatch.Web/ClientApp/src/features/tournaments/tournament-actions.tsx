import { useState } from 'react'
import { Archive, ArchiveRestore, CircleX, Ellipsis, Pencil, Settings2, ChevronDown } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Popover, PopoverTrigger, PopoverContent } from '@/components/ui/popover'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { useTournamentPreviewStore, canApplyAction, type TournamentAction } from './tournament-preview-store'
import type { TournamentPreview } from './tournament-preview-data'

const actions = [
  { id: 'archive', icon: Archive },
  { id: 'restore', icon: ArchiveRestore },
  { id: 'cancel', icon: CircleX },
  { id: 'abort', icon: CircleX },
] as const

export function TournamentActions({ tournament, administrator }: { tournament: TournamentPreview; administrator: boolean }) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const [pending, setPending] = useState<TournamentAction | null>(null)
  const apply = useTournamentPreviewStore(state => state.applyAction)
  const base = '/tournaments/' + tournament.id
  const editable = administrator && !tournament.archived && tournament.status === 'upcoming'
  const available = administrator ? actions.filter(action => canApplyAction(tournament, action.id)) : []
  const destructive = pending === 'cancel' || pending === 'abort'
  return <>
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild><Button type="button" variant="outline" size="sm"><Ellipsis />{t('tournamentActions.title')}<ChevronDown className="size-3" /></Button></PopoverTrigger>
      <PopoverContent align="end" className="dark w-64 p-1.5">
        <Button asChild variant="ghost" className="w-full justify-start" onClick={() => setOpen(false)}><Link to={base + '/view'}><Settings2 />{t('tournamentDetails.viewConfiguration')}</Link></Button>
        {editable && <Button asChild variant="ghost" className="w-full justify-start" onClick={() => setOpen(false)}><Link to={base + '/edit'}><Pencil />{t('tournamentDetails.editConfiguration')}</Link></Button>}
        {!!available.length && <div className="my-1 border-t" />}
        {available.map(({id, icon: Icon}) => <Button key={id} type="button" variant="ghost" className={'w-full justify-start ' + (id === 'cancel' || id === 'abort' ? 'text-destructive hover:text-destructive' : '')} onClick={() => { setOpen(false); setPending(id) }}><Icon />{t(`tournamentActions.${id}`)}</Button>)}
      </PopoverContent>
    </Popover>
    <Dialog open={pending !== null} onOpenChange={next => { if (!next) setPending(null) }}>
      <DialogContent className="dark" showCloseButton={false}>
        {pending && <>
          <DialogHeader><DialogTitle>{t(`tournamentActions.${pending}`)}</DialogTitle><DialogDescription>{t(`tournamentActions.${pending}Confirm` as 'tournamentActions.cancelConfirm', { name: tournament.name })}</DialogDescription></DialogHeader>
          <p className="text-xs text-muted-foreground">{t('tournamentActions.preview')}</p>
          <DialogFooter><Button type="button" variant="outline" onClick={() => setPending(null)}>{t('common.close')}</Button><Button type="button" variant={destructive ? 'destructive' : 'default'} disabled={!administrator || !canApplyAction(tournament, pending)} onClick={() => { if (administrator) apply(tournament.id, pending); setPending(null) }}>{t(`tournamentActions.${pending}`)}</Button></DialogFooter>
        </>}
      </DialogContent>
    </Dialog>
  </>
}
