import { ContentState } from '@/components/organisms/content-state'
import { useGetRoleSettings } from '@/api/generated/roles/roles'
import { useRef, useState, type ReactNode, type FormEvent } from 'react'
import { Navigate, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { UserRound, Gamepad2, Send, Shield, KeyRound, Ban, Trash2, type LucideIcon } from 'lucide-react'
import { Accordion, AccordionItem, AccordionTrigger, AccordionContent } from '@/components/ui/accordion'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem } from '@/components/ui/select'
import { Label } from '@/components/ui/label'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { PlayerAvatarEditor } from './player-avatar-editor'
import { readAvatar } from './player-avatar-file'
import type { PlayerAccountDetails, UpdatePlayerCommand } from '@/api/generated/models'
import { usePlayerProfile, type PlayerProfileContext } from './player-profile-context'
import { useUpdateAccount } from './player-queries'
import { PlayerActionDialog } from './player-action-dialog'
import { TelegramAccountLink } from './telegram-account-link'

function SettingsSection({ value, title, icon: Icon, children }: { value:string; title:string; icon:LucideIcon; children:ReactNode }) {
  return <AccordionItem value={value} className="w-full rounded-xl border bg-card not-last:border-b">
    <AccordionTrigger className="items-center gap-3 px-4 py-4 text-start hover:bg-muted/30 hover:no-underline data-[state=open]:rounded-b-none"><Icon className="size-5 shrink-0 text-primary"/><span className="flex-1">{title}</span></AccordionTrigger>
    <AccordionContent className="border-t px-4 pt-5 pb-6 sm:px-6 sm:pt-6"><div className="mx-auto w-full max-w-xl">{children}</div></AccordionContent>
  </AccordionItem>
}

function SettingsForm({player,self,administrator,account,initialSection,autoConnectTelegram}:PlayerProfileContext&{account:PlayerAccountDetails;initialSection:string;autoConnectTelegram:boolean}) {
  const {t,i18n}=useTranslation()
  const update=useUpdateAccount(self)
  const [name,setName]=useState(player.displayName)
  const [username,setUsername]=useState(account.userName)
  const [email,setEmail]=useState(account.email??'')
  const [avatar,setAvatar]=useState<File|null>(null)
  const [preparing,setPreparing]=useState(false)
  const [avatarReadError,setAvatarReadError]=useState(false)
  const savingPersonal=useRef(false)
  const busy=preparing||update.isPending
  const roles=useGetRoleSettings({ query: { enabled: administrator && !self } })
  const [role,setRole]=useState(account.roles[0] ?? 'Player')
  const [saved,setSaved]=useState<'personal'|'role'|null>(null)
  const [action,setAction]=useState<'reset'|'delete'|'disable'|null>(null)
  const base:UpdatePlayerCommand={id:player.id,displayName:player.displayName,userName:account.userName,email:account.email,role:null,isDisabled:null}
  const submitPersonal=async(event:FormEvent<HTMLFormElement>)=>{
    event.preventDefault()
    if(savingPersonal.current||busy)return
    savingPersonal.current=true;setPreparing(true);setSaved(null);setAvatarReadError(false)
    let image:string|undefined
    try { image=avatar?await readAvatar(avatar):undefined }
    catch { setAvatarReadError(true);setPreparing(false);savingPersonal.current=false;return }
    setPreparing(false)
    update.mutate({id:player.id,data:{...base,displayName:name.trim(),userName:administrator?username.trim():account.userName,email:email.trim()||null,avatar:image}},{onSuccess:()=>{setAvatar(null);setSaved('personal')},onSettled:()=>{savingPersonal.current=false}})
  }
  const submitRole=(event:FormEvent<HTMLFormElement>)=>{
    event.preventDefault();setSaved(null)
    update.mutate({id:player.id,data:{...base,role}},{onSuccess:()=>setSaved('role')})
  }
  const updateField=(setter:(value:string)=>void,value:string)=>{setter(value);setSaved(null);update.reset()}
  const failure=update.error&&<p role="alert" className="text-sm text-destructive">{t(update.error.status===400?'players.invalid':'players.operationFailed')}</p>
  return <>
    <Accordion type="multiple" defaultValue={[initialSection]} className="gap-3" dir={i18n.dir()}>
      <SettingsSection value="personal" title={t('profile.personal')} icon={UserRound}>
        <form className="flex flex-col gap-4" onSubmit={submitPersonal}>
          <PlayerAvatarEditor name={name} src={player.avatarUrl??undefined} file={avatar} disabled={busy}
            onChange={file=>{setAvatar(file);setSaved(null);setAvatarReadError(false);update.reset()}} />
          <div className="flex flex-col gap-2"><Label htmlFor="name">{t('players.name')}</Label><Input id="name" required maxLength={256} value={name} disabled={busy} onChange={e=>updateField(setName,e.target.value)}/></div>
          <div className="flex flex-col gap-2"><Label htmlFor="username">{t('players.username')}</Label><Input id="username" required maxLength={256} value={username} disabled={!administrator||busy} onChange={e=>updateField(setUsername,e.target.value)}/></div>
          <div className="flex flex-col gap-2"><Label htmlFor="email">{t('players.email')}</Label><Input id="email" type="email" maxLength={256} value={email} disabled={busy} onChange={e=>updateField(setEmail,e.target.value)}/></div>
          {avatarReadError&&<p role="alert" className="text-sm text-destructive">{t('profile.avatarReadFailed')}</p>}
          {failure}<div className="flex flex-wrap items-center justify-end gap-3">{saved==='personal'&&<p role="status" className="me-auto text-sm text-emerald-400">{t('profile.saved')}</p>}<Button type="submit" disabled={busy}>{t('players.save')}</Button></div>
        </form>
      </SettingsSection>
      <SettingsSection value="connected" title={t('profile.connected')} icon={Gamepad2}>
        <div className="flex flex-col gap-4">
          <div className="flex items-start gap-3"><Gamepad2 className="mt-7 size-5 text-primary"/><div className="min-w-0 flex-1"><Label htmlFor="gameIdentity">{t('profile.gameIdentity')}</Label><Input id="gameIdentity" className="mt-2" value={account.gameIdentity??''} readOnly/></div></div>
          <div className="flex items-start gap-3"><Send className="mt-7 size-5 text-primary"/><div className="min-w-0 flex-1 space-y-2"><Label htmlFor="telegram">{t('profile.telegram')}</Label><Input id="telegram" value={account.telegram??''} readOnly/>{self&&<TelegramAccountLink playerId={player.id} linked={!!account.telegram} autoStart={autoConnectTelegram}/>}</div></div>
          <p className="text-xs text-muted-foreground">{t('profile.connectedManaged')}</p>
        </div>
      </SettingsSection>
      {self&&<SettingsSection value="security" title={t('profile.security')} icon={Shield}>
        <div className="flex flex-col gap-4">
          {(['currentPassword','newPassword','confirmPassword'] as const).map(key=><div key={key} className="flex flex-col gap-2"><Label htmlFor={key}>{t(`profile.${key}`)}</Label><Input id={key} type="password" autoComplete={key==='currentPassword'?'current-password':'new-password'} disabled/></div>)}
          <ContentState mode="error" message={t('profile.passwordChangeUnavailable')} /><Button disabled className="self-end">{t('profile.changePassword')}</Button>
        </div>
      </SettingsSection>}
      {administrator&&<SettingsSection value="administration" title={t('profile.administration')} icon={Shield}>
        <div className="flex flex-col gap-3">
          {!self&&<form className="flex flex-col gap-2" onSubmit={submitRole}><Label htmlFor="profile-role">{t('players.role')}</Label><div className="flex w-full items-center gap-2"><Select value={role} dir={i18n.dir()} onValueChange={value=>updateField(setRole,value)}><SelectTrigger id="profile-role" className="min-w-0 flex-1 border bg-background dark:bg-background"><SelectValue/></SelectTrigger><SelectContent><SelectItem value="Player">{t('players.regular')}</SelectItem><SelectItem value="Administrator">{t('players.administrator')}</SelectItem>{roles.data?.roles.filter(r=>!r.system).map(r=><SelectItem key={r.id} value={r.name}>{r.name}</SelectItem>)}</SelectContent></Select><Button type="submit" disabled={update.isPending}>{t('players.save')}</Button></div>{saved==='role'&&<p role="status" className="text-sm text-emerald-400">{t('profile.saved')}</p>}{failure}</form>}
          <Button variant="outline" className="justify-start" onClick={()=>setAction('reset')}><KeyRound/>{t('players.reset')}</Button>
          <Button variant="outline" disabled={self} className="justify-start" onClick={()=>{update.reset();setAction('disable')}}><Ban/>{t(account.isDisabled?'profile.enable':'profile.disable')}</Button>
          <Button variant="outline" disabled={self} className="justify-start text-destructive hover:text-destructive" onClick={()=>setAction('delete')}><Trash2/>{t('players.delete')}</Button>
        </div>
      </SettingsSection>}
    </Accordion>
    {(action==='reset'||action==='delete')&&<PlayerActionDialog player={player} action={action} onClose={()=>setAction(null)}/>}
    <Dialog open={action==='disable'} onOpenChange={v=>{if(!v&&!update.isPending)setAction(null)}}><DialogContent className="dark"><DialogHeader><DialogTitle>{t(account.isDisabled?'profile.enable':'profile.disable')}</DialogTitle><DialogDescription>{t('profile.disableConfirm',{name:player.displayName})}</DialogDescription></DialogHeader>{failure}<DialogFooter><Button variant="outline" disabled={update.isPending} onClick={()=>setAction(null)}>{t('common.close')}</Button><Button disabled={update.isPending} onClick={()=>update.mutate({id:player.id,data:{...base,isDisabled:!account.isDisabled}},{onSuccess:()=>setAction(null)})}>{t(account.isDisabled?'profile.enable':'profile.disable')}</Button></DialogFooter></DialogContent></Dialog>
  </>
}

export function PlayerSettingsPage() {
  const context=usePlayerProfile()
  const [params]=useSearchParams()
  const autoConnectTelegram=context.self&&params.get('connectTelegram')==='1'
  const initialSection=autoConnectTelegram||params.get('section')==='connected'?'connected':params.get('section')==='administration'&&context.administrator?'administration':'personal'
  if(context.player.isBot||!context.player.account||(!context.self&&!context.administrator))return <Navigate to="../overview" replace/>
  return <SettingsForm key={context.player.id+':'+initialSection} {...context} account={context.player.account} initialSection={initialSection} autoConnectTelegram={autoConnectTelegram}/>
}
