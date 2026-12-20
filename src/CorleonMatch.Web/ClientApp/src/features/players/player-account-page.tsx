import { useGetRoleSettings } from '@/api/generated/roles/roles'
import { useState } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { ArrowLeft, UserRound } from 'lucide-react'
import { useSession } from '@/features/auth/auth-queries'
import { Button } from '@/components/ui/button'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem } from '@/components/ui/select'
import { Label } from '@/components/ui/label'
import { useCreateAccount } from './player-queries'

function AccountForm() {
  const {t,i18n}=useTranslation()
  const create=useCreateAccount()
  const roles=useGetRoleSettings()
  const [name,setName]=useState('')
  const [username,setUsername]=useState('')
  const [email,setEmail]=useState('')
  const [role,setRole]=useState('Player')
  return <div className="flex max-w-2xl flex-col gap-4">
    <Button asChild variant="ghost" className="w-fit" onClick={()=>create.reset()}><Link to="/players"><ArrowLeft className="rtl:rotate-180"/>{t('players.back')}</Link></Button>
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><UserRound className="size-5 text-primary"/>{t('players.create')}</CardTitle></CardHeader><CardContent>
      {create.data?<div className="flex flex-col gap-3"><p className="text-sm text-muted-foreground">{t('players.temporaryPassword')}</p><Label htmlFor="temporary-password">{t('players.password')}</Label><Input id="temporary-password" dir="ltr" readOnly value={create.data.password} onFocus={e=>e.target.select()}/><Button asChild><Link to={'/players/'+encodeURIComponent(create.data.id)}>{t('players.details')}</Link></Button></div>:
      <form className="flex flex-col gap-4" onSubmit={e=>{e.preventDefault();create.mutate({data:{displayName:name.trim(),userName:username.trim(),email:email.trim()||null,role}})}}>
        <div className="flex flex-col gap-2"><Label htmlFor="name">{t('players.name')}</Label><Input id="name" required maxLength={256} value={name} onChange={e=>setName(e.target.value)}/></div>
        <div className="flex flex-col gap-2"><Label htmlFor="username">{t('players.username')}</Label><Input id="username" required maxLength={256} value={username} onChange={e=>setUsername(e.target.value)}/></div>
        <div className="flex flex-col gap-2"><Label htmlFor="email">{t('players.email')}</Label><Input id="email" type="email" maxLength={256} value={email} onChange={e=>setEmail(e.target.value)}/></div>
        <div className="flex flex-col gap-2"><Label htmlFor="role">{t('players.role')}</Label><Select value={role} dir={i18n.dir()} onValueChange={setRole}><SelectTrigger id="role" className="w-full data-[size=default]:h-9 border bg-background dark:bg-background"><SelectValue/></SelectTrigger><SelectContent><SelectItem value="Player">{t('players.regular')}</SelectItem><SelectItem value="Administrator">{t('players.administrator')}</SelectItem>{roles.data?.roles.filter(r=>!r.system).map(r=><SelectItem key={r.id} value={r.name}>{r.name}</SelectItem>)}</SelectContent></Select></div>
        {create.error&&<p role="alert" className="text-sm text-destructive">{t(create.error.status===400?'players.invalid':'players.operationFailed')}</p>}
        <div className="flex justify-end gap-2"><Button asChild variant="outline"><Link to="/players">{t('common.close')}</Link></Button><Button type="submit" disabled={create.isPending}>{t('players.create')}</Button></div>
      </form>}
    </CardContent></Card>
  </div>
}

export function PlayerAccountPage() {
  const {user}=useSession()
  if(!user?.grantedPermissions?.includes('users.manage'))return <Navigate to="/players" replace/>
  return <AccountForm/>
}
