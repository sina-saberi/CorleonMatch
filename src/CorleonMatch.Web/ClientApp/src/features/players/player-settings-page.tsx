import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { UserRound, Gamepad2, Send, Shield, KeyRound, Ban, Trash2 } from 'lucide-react'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { usePlayerProfile } from './player-profile-context'
import { usePlayerPreviewStore, temporaryPassword, type PlayerAccount, type AccountInput } from './player-preview-store'

function SettingsForm({player,self,administrator}:{player:PlayerAccount;self:boolean;administrator:boolean}){
 const {t}=useTranslation()
 const navigate=useNavigate()
 const players=usePlayerPreviewStore(s=>s.players)
 const edit=usePlayerPreviewStore(s=>s.edit)
 const ensure=usePlayerPreviewStore(s=>s.ensure)
 const remove=usePlayerPreviewStore(s=>s.remove)
 const toggleDisabled=usePlayerPreviewStore(s=>s.toggleDisabled)
 const [input,setInput]=useState<AccountInput>({name:player.name,username:player.username,email:player.email,role:player.role,avatar:player.avatar,gameIdentity:player.gameIdentity??'',telegram:player.telegram??''})
 const [status,setStatus]=useState<'saved'|'invalid'|null>(null)
 const [action,setAction]=useState<'reset'|'disable'|'delete'|null>(null)
 const [password,setPassword]=useState('')
 const close=()=>{setAction(null);setPassword('')}
 const update=(key:keyof AccountInput,value:string)=>{setInput(v=>({...v,[key]:value}));setStatus(null)}
 const field=(key:'name'|'username'|'email'|'gameIdentity'|'telegram',disabled=false)=><div className="flex flex-col gap-2"><Label htmlFor={key}>{t(key==='gameIdentity'||key==='telegram'?`profile.${key}`:`players.${key}`)}</Label><Input id={key} value={input[key]??''} disabled={disabled} type={key==='email'?'email':'text'} maxLength={key==='email'?254:100} required={key==='name'||key==='username'} onChange={e=>update(key,e.target.value)}/></div>
 return <div className="grid items-start gap-3 lg:grid-cols-2">
  <form className="flex min-w-0 flex-col gap-3" onSubmit={e=>{e.preventDefault();if(!self&&!administrator)return;const values={...input,name:input.name.trim(),username:administrator?input.username.trim():player.username,email:input.email.trim(),role:administrator&&!self?input.role:player.role};if(!values.name||!values.username||players.some(p=>p.id!==player.id&&p.username.toLowerCase()===values.username.toLowerCase())){setStatus('invalid');return}ensure(player);edit(player.id,values);setStatus('saved')}}>
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><UserRound className="size-5 text-primary"/>{t('profile.personal')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3"><PlayerAvatar name={input.name} src={input.avatar} className="size-16 text-xl"/><div className="min-w-0 flex-1"><Label htmlFor="avatar">{t('profile.avatar')}</Label><Input id="avatar" type="file" accept="image/png,image/jpeg,image/webp" className="mt-2" onChange={e=>{const file=e.target.files?.[0];if(!file||file.size>2*1024*1024||!['image/png','image/jpeg','image/webp'].includes(file.type))return;const reader=new FileReader();reader.onload=()=>{if(typeof reader.result==='string')update('avatar',reader.result)};reader.readAsDataURL(file)}}/></div>{input.avatar&&<Button type="button" variant="outline" size="sm" onClick={()=>update('avatar','')}>{t('profile.removeAvatar')}</Button>}</div>
      {field('name')}{field('username',!administrator)}{field('email')}
    </CardContent></Card>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('profile.connected')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-4"><div className="flex items-start gap-3"><Gamepad2 className="mt-7 size-5 text-primary"/><div className="min-w-0 flex-1">{field('gameIdentity')}</div></div><div className="flex items-start gap-3"><Send className="mt-7 size-5 text-primary"/><div className="min-w-0 flex-1">{field('telegram')}</div></div></CardContent></Card>
    {administrator&&!self&&<Card className="border ring-0"><CardHeader><CardTitle>{t('players.role')}</CardTitle></CardHeader><CardContent><select aria-label={t('players.role')} value={input.role} className="h-9 w-full rounded-lg border bg-background px-3 text-sm" onChange={e=>update('role',e.target.value)}><option value="Player">{t('players.regular')}</option><option value="Administrator">{t('players.administrator')}</option></select></CardContent></Card>}
    {status&&<p role="status" className={status==='invalid'?'text-sm text-destructive':'text-sm text-emerald-400'}>{t(status==='invalid'?'players.invalid':'profile.saved')}</p>}
    <Button type="submit" className="self-end">{t('players.save')}</Button>
  </form>
  <div className="flex min-w-0 flex-col gap-3">
    {self&&<Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Shield className="size-5 text-primary"/>{t('profile.security')}</CardTitle></CardHeader><CardContent><form className="flex flex-col gap-3" onSubmit={e=>e.preventDefault()}>{(['currentPassword','newPassword','confirmPassword'] as const).map(key=><div key={key} className="flex flex-col gap-2"><Label htmlFor={key}>{t(`profile.${key}`)}</Label><Input id={key} type="password" autoComplete={key==='currentPassword'?'current-password':'new-password'} disabled/></div>)}<Button disabled type="submit" className="self-end">{t('profile.changePassword')}</Button></form></CardContent></Card>}
    {administrator&&<Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Shield className="size-5 text-primary"/>{t('profile.administration')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-2"><Button variant="outline" className="justify-start" onClick={()=>setAction('reset')}><KeyRound/>{t('players.reset')}</Button><Button variant="outline" disabled={self} className="justify-start" onClick={()=>setAction('disable')}><Ban/>{t(player.disabled?'profile.enable':'profile.disable')}</Button><Button variant="outline" disabled={self} className="justify-start text-destructive hover:text-destructive" onClick={()=>setAction('delete')}><Trash2/>{t('players.delete')}</Button></CardContent></Card>}
  </div>
  <Dialog open={action!==null} onOpenChange={v=>{if(!v)close()}}><DialogContent className="dark"><DialogHeader><DialogTitle>{t(action==='delete'?'players.delete':action==='disable'?(player.disabled?'profile.enable':'profile.disable'):'players.reset')}</DialogTitle><DialogDescription>{t(action==='delete'?'players.deleteConfirm':action==='disable'?'profile.disableConfirm':'players.resetConfirm',{name:player.name})}</DialogDescription></DialogHeader>{password&&<><p className="text-xs text-muted-foreground">{t('players.temporaryPreview')}</p><Input readOnly dir="ltr" value={password} onFocus={e=>e.target.select()}/></>}<DialogFooter><Button variant="outline" onClick={close}>{t('common.close')}</Button>{!password&&<Button disabled={!administrator||(self&&action!=='reset')} variant={action==='delete'?'destructive':'default'} onClick={()=>{if(!administrator)return;if(action==='reset')setPassword(temporaryPassword());else if(!self&&action==='disable'){toggleDisabled(player.id);close()}else if(!self&&action==='delete'){remove(player.id);close();navigate('/players')}}}>{t(action==='delete'?'players.delete':action==='disable'?(player.disabled?'profile.enable':'profile.disable'):'players.reset')}</Button>}</DialogFooter></DialogContent></Dialog>
 </div>
}
export function PlayerSettingsPage(){
 const context=usePlayerProfile()
 if(context.player.removed||(!context.self&&!context.administrator))return <Navigate to="../overview" replace/>
 return <SettingsForm key={context.player.id} {...context}/>
}
