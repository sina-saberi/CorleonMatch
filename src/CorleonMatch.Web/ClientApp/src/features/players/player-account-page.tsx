// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { ArrowLeft, UserRound } from 'lucide-react'
import { useSession } from '@/features/auth/auth-queries'
import { Button } from '@/components/ui/button'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { Label } from '@/components/ui/label'
import { usePlayerPreviewStore, temporaryPassword, type AccountInput, type PlayerAccount } from './player-preview-store'

function AccountForm({ player }: { player?: PlayerAccount }) {
  const {t}=useTranslation()
  const {user}=useSession()
  const navigate=useNavigate()
  const players=usePlayerPreviewStore(s=>s.players)
  const add=usePlayerPreviewStore(s=>s.add)
  const edit=usePlayerPreviewStore(s=>s.edit)
  const [input,setInput]=useState<AccountInput>(()=>({name:player?.name??'',username:player?.username??'',email:player?.email??'',role:player?.role??'Player'}))
  const [password,setPassword]=useState('')
  const [error,setError]=useState(false)
  const self=!!player&&(player.id===user?.id||player.name===user?.name||player.id==='sina-corleon')
  const administrator=!!user?.roles.includes('Administrator')
  const back='/players'
  return <div className="flex max-w-2xl flex-col gap-4">
    <Button asChild variant="ghost" className="w-fit"><Link to={back}><ArrowLeft className="rtl:rotate-180"/>{t('players.back')}</Link></Button>
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><UserRound className="size-5 text-primary"/>{t(player?'players.edit':'players.create')}</CardTitle></CardHeader><CardContent>
      {password?<div className="flex flex-col gap-3"><p className="text-sm text-muted-foreground">{t('players.temporaryPreview')}</p><Label htmlFor="temporary-password">{t('players.password')}</Label><Input id="temporary-password" dir="ltr" readOnly value={password} onFocus={e=>e.target.select()}/><Button onClick={()=>navigate(back)}>{t('players.back')}</Button></div>:
      <form className="flex flex-col gap-4" onSubmit={e=>{e.preventDefault();if(!administrator)return;const values={...input,name:input.name.trim(),username:input.username.trim(),email:input.email.trim(),role:self&&player?player.role:input.role};if(!values.name||!values.username||players.some(p=>p.id!==player?.id&&p.username.toLowerCase()===values.username.toLowerCase())){setError(true);return}if(player){edit(player.id,values);navigate(back)}else{add(values);setPassword(temporaryPassword())}}}>
        {(['name','username','email'] as const).map(key=><div key={key} className="flex flex-col gap-2"><Label htmlFor={key}>{t(`players.${key}`)}</Label><Input id={key} required={key!=='email'} type={key==='email'?'email':'text'} maxLength={key==='email'?254:100} value={input[key]} onChange={e=>{setInput(v=>({...v,[key]:e.target.value}));setError(false)}} /></div>)}
        <div className="flex flex-col gap-2"><Label htmlFor="role">{t('players.role')}</Label><Select disabled={self} value={input.role} dir={document.documentElement.dir==='rtl'?'rtl':'ltr'} onValueChange={value=>setInput(v=>({...v,role:value==='Administrator'?'Administrator':'Player'}))}><SelectTrigger id="role" className="w-full data-[size=default]:h-9 border bg-background dark:bg-background"><SelectValue/></SelectTrigger><SelectContent><SelectGroup><SelectItem value="Player">{t('players.regular')}</SelectItem><SelectItem value="Administrator">{t('players.administrator')}</SelectItem></SelectGroup></SelectContent></Select></div>
        {error&&<p role="alert" className="text-sm text-destructive">{t('players.invalid')}</p>}
        <div className="flex justify-end gap-2"><Button asChild variant="outline"><Link to={back}>{t('common.close')}</Link></Button><Button type="submit">{t(player?'players.save':'players.create')}</Button></div>
      </form>}
    </CardContent></Card>
  </div>
}

export function PlayerAccountPage() {
  const {id}=useParams()
  const {user}=useSession()
  const player=usePlayerPreviewStore(s=>s.players.find(p=>p.id===id&&!p.removed))
  if(!user?.roles.includes('Administrator')||(id&&!player))return <Navigate to="/players" replace/>
  return <AccountForm key={id??'create'} player={player}/>
}
