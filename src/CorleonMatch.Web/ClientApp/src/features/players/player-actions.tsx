import { useState } from 'react'
import { Ellipsis, UserRound, Pencil, KeyRound, Trash2, Link2 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import type { PlayerCatalogItem } from '@/api/generated/models'
import { PlayerActionDialog } from './player-action-dialog'
import { PlayerGameLinkDialog } from './player-game-link-dialog'
import { useCreateGameLinkCode } from '@/api/generated/game-link-codes/game-link-codes'

export function PlayerActions({ player, administrator, self }: { player: PlayerCatalogItem; administrator: boolean; self: boolean }) {
  const { t }=useTranslation()
  const [open,setOpen]=useState(false)
  const [action,setAction]=useState<'reset'|'delete'|'link'|null>(null)
  const linkCode=useCreateGameLinkCode({mutation:{retry:false,gcTime:0}})
  const path='/players/'+encodeURIComponent(player.id)
  const allowed=administrator&&!player.isBot
  const canEdit=!player.isBot&&(administrator||self)
  const reason=player.isBot?t('players.botAccountUnavailable'):t('players.adminRequired')
  return <>
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild><Button variant="ghost" size="icon" aria-label={t('players.actionsFor',{name:player.displayName})}><Ellipsis/></Button></PopoverTrigger>
      <PopoverContent align="end" className="dark w-56 p-1.5">
        <Button asChild variant="ghost" className="w-full justify-start"><Link to={path} onClick={()=>setOpen(false)}><UserRound/>{t('players.details')}</Link></Button>
        {canEdit?<Button asChild variant="ghost" className="w-full justify-start"><Link to={path+'/settings'} onClick={()=>setOpen(false)}><Pencil/>{t('players.edit')}</Link></Button>:<div title={reason}><Button disabled variant="ghost" className="w-full justify-start"><Pencil/>{t('players.edit')}</Button></div>}
        {self&&!player.isBot&&<Button type="button" variant="ghost" className="w-full justify-start" onClick={()=>{setOpen(false);setAction('link');linkCode.reset();linkCode.mutate()}}><Link2/>{t('gameLinkCode.title')}</Button>}
        <div title={!allowed?reason:undefined}><Button disabled={!allowed} variant="ghost" className="w-full justify-start" onClick={()=>{setOpen(false);setAction('reset')}}><KeyRound/>{t('players.reset')}</Button></div>
        <div className="my-1 border-t"/>
        <div title={self?t('players.noSelfDelete'):!allowed?reason:undefined}><Button disabled={!allowed||self} variant="ghost" className="w-full justify-start text-destructive hover:text-destructive" onClick={()=>{setOpen(false);setAction('delete')}}><Trash2/>{t('players.delete')}</Button></div>
      </PopoverContent>
    </Popover>
    {action==='link'&&<PlayerGameLinkDialog playerId={player.id} receipt={linkCode.data} pending={linkCode.isPending} failed={linkCode.isError}
      onGenerate={()=>{linkCode.reset();linkCode.mutate()}} onClose={()=>{linkCode.reset();setAction(null)}}/>}
    {(action==='reset'||action==='delete')&&<PlayerActionDialog player={player} action={action} onClose={()=>setAction(null)}/>}
  </>
}
