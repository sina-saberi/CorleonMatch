import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import type { PlayerCatalogItem } from '@/api/generated/models'
import { useDeleteAccount, useResetAccountPassword } from './player-queries'

export function PlayerActionDialog({ player, action, onClose }: { player:PlayerCatalogItem; action:'reset'|'delete'; onClose:()=>void }) {
  const {t}=useTranslation()
  const navigate=useNavigate()
  const reset=useResetAccountPassword()
  const remove=useDeleteAccount()
  const pending=reset.isPending||remove.isPending
  const password=reset.data?.password
  const error=reset.error||remove.error
  const close=()=>{if(!pending){reset.reset();remove.reset();onClose()}}
  return <Dialog open onOpenChange={v=>{if(!v)close()}}>
    <DialogContent className="dark">
      <DialogHeader><DialogTitle>{t(action==='delete'?'players.delete':'players.reset')}</DialogTitle><DialogDescription>{t(action==='delete'?'players.deleteConfirm':'players.resetConfirm',{name:player.displayName})}</DialogDescription></DialogHeader>
      {password&&<div className="flex flex-col gap-2"><p className="text-xs text-muted-foreground">{t('players.temporaryPassword')}</p><Input readOnly dir="ltr" value={password} aria-label={t('players.password')} onFocus={e=>e.target.select()}/></div>}
      {error&&<p role="alert" className="text-sm text-destructive">{t(action==='delete'&&error.status===409?'players.deleteReferenced':'players.operationFailed')}</p>}
      <DialogFooter><Button variant="outline" disabled={pending} onClick={close}>{t('common.close')}</Button>{!password&&<Button disabled={pending} variant={action==='delete'?'destructive':'default'} onClick={()=>{
        if(action==='reset')reset.mutate({id:player.id})
        else remove.mutate({id:player.id},{onSuccess:()=>{navigate('/players');onClose()}})
      }}>{t(action==='delete'?'players.delete':'players.reset')}</Button>}</DialogFooter>
    </DialogContent>
  </Dialog>
}
