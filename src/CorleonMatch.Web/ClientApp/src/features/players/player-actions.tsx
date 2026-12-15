import { useState } from 'react'
import { Ellipsis, UserRound, Pencil, KeyRound, Trash2 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { usePlayerPreviewStore, temporaryPassword, type PlayerAccount } from './player-preview-store'

export function PlayerActions({ player, administrator, self, readOnly = false }: { player: PlayerAccount; administrator: boolean; self: boolean; readOnly?: boolean }) {
  const { t } = useTranslation()
  const [open,setOpen] = useState(false)
  const [action,setAction] = useState<'reset'|'delete'|null>(null)
  const [password,setPassword] = useState('')
  const remove = usePlayerPreviewStore(s=>s.remove)
  const allowed = administrator && !player.removed && !readOnly
  const reason = t('players.adminRequired')
  const close = () => { setAction(null); setPassword('') }
  return <>
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild><Button variant="ghost" size="icon" aria-label={t('players.actionsFor',{name:player.name})}><Ellipsis /></Button></PopoverTrigger>
      <PopoverContent align="end" className="dark w-56 p-1.5">
        <Button disabled={readOnly} asChild={!readOnly} variant="ghost" className="w-full justify-start">{readOnly ? <><UserRound />{t('players.details')}</> : <Link to={'/players/'+player.id} onClick={()=>setOpen(false)}><UserRound />{t('players.details')}</Link>}</Button>
        {allowed ? <Button asChild variant="ghost" className="w-full justify-start"><Link to={'/players/'+player.id+'/settings?section=administration'} onClick={()=>setOpen(false)}><Pencil />{t('players.edit')}</Link></Button> : <div title={reason}><Button disabled variant="ghost" className="w-full justify-start"><Pencil />{t('players.edit')}</Button></div>}
        <div title={!allowed ? reason : undefined}><Button disabled={!allowed} variant="ghost" className="w-full justify-start" onClick={()=>{setOpen(false);setAction('reset')}}><KeyRound />{t('players.reset')}</Button></div>
        <div className="my-1 border-t"/>
        <div title={self ? t('players.noSelfDelete') : !allowed ? reason : undefined}><Button disabled={!allowed||self} variant="ghost" className="w-full justify-start text-destructive hover:text-destructive" onClick={()=>{setOpen(false);setAction('delete')}}><Trash2 />{t('players.delete')}</Button></div>
      </PopoverContent>
    </Popover>
    <Dialog open={action!==null} onOpenChange={v=>{if(!v)close()}}>
      <DialogContent className="dark">
        <DialogHeader><DialogTitle>{t(action==='delete'?'players.delete':'players.reset')}</DialogTitle><DialogDescription>{t(action==='delete'?'players.deleteConfirm':'players.resetConfirm',{name:player.name})}</DialogDescription></DialogHeader>
        {password && <div className="flex flex-col gap-2"><p className="text-xs text-muted-foreground">{t('players.temporaryPreview')}</p><Input readOnly dir="ltr" value={password} aria-label={t('players.password')} onFocus={e=>e.target.select()}/></div>}
        <DialogFooter><Button variant="outline" onClick={close}>{t('common.close')}</Button>{!password&&<Button disabled={!allowed||(action==='delete'&&self)} variant={action==='delete'?'destructive':'default'} onClick={()=>{if(!allowed)return;if(action==='delete'&&!self){remove(player.id);close()}else if(action==='reset')setPassword(temporaryPassword())}}>{t(action==='delete'?'players.delete':'players.reset')}</Button>}</DialogFooter>
      </DialogContent>
    </Dialog>
  </>
}
