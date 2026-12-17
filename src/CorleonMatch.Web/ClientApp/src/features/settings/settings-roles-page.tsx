// TODO(BACKEND_BINDING): settings, permissions, audit and Telegram controls on this page still use local preview state. They are outside the bot-match execution/reporting path and do not configure backend services.
import { useState } from 'react'
import { Plus, ShieldCheck, LockKeyhole, Trash2, Check, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useSession } from '@/features/auth/auth-queries'
import { usePlayerPreviewStore } from '@/features/players/player-preview-store'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Textarea } from '@/components/ui/textarea'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { permissionGroups, permissions, useSettingsPreviewStore, type Role, type Permission } from './settings-preview-store'

function RoleEditor({role,onDelete,onSaved}:{role:Role;onDelete:()=>void;onSaved:(id:string)=>void}){
 const {t,i18n}=useTranslation()
 const {user}=useSession()
 const save=useSettingsPreviewStore(s=>s.saveRole)
 const [draft,setDraft]=useState(role)
 const [status,setStatus]=useState<'saved'|'invalid'|null>(null)
 const update=(patch:Partial<Role>)=>{setDraft(v=>({...v,...patch}));setStatus(null)}
 const toggle=(p:Permission)=>update({permissions:draft.permissions.includes(p)?draft.permissions.filter(x=>x!==p):[...draft.permissions,p]})
 const n=(v:number)=>formatNumber(v,resolveLanguage(i18n.resolvedLanguage))
 return <Card className="min-w-0 border ring-0"><CardHeader><div className="flex flex-wrap items-center justify-between gap-2"><CardTitle className="flex items-center gap-2"><ShieldCheck className="size-5 text-primary"/>{role.name||t('adminSettings.createRole')}</CardTitle>{role.system&&<span className="flex items-center gap-1 text-xs text-muted-foreground"><LockKeyhole className="size-3.5"/>{t('adminSettings.systemRole')}</span>}</div></CardHeader><CardContent><form className="flex flex-col gap-4" onSubmit={e=>{e.preventDefault();if(!user?.roles.includes('Administrator')||role.system)return;if(save(draft,user.name)){setStatus('saved');onSaved(draft.id)}else setStatus('invalid')}}>
 <div className="grid gap-3 sm:grid-cols-2"><div className="flex flex-col gap-2"><Label htmlFor="role-name">{t('adminSettings.roleName')}</Label><Input id="role-name" required maxLength={60} disabled={role.system} value={draft.name} onChange={e=>update({name:e.target.value})}/></div><div className="flex flex-col gap-2"><Label htmlFor="role-description">{t('adminSettings.roleDescription')}</Label><Input id="role-description" maxLength={200} disabled={role.system} value={draft.description} onChange={e=>update({description:e.target.value})}/></div></div>
 <div className="flex items-center justify-between gap-2"><h3 className="font-semibold">{t('adminSettings.permissions')}</h3><span className="text-xs tabular-nums text-muted-foreground">{n(draft.permissions.length)} / {n(permissions.length)}</span></div>
 <div className="grid items-start gap-3 sm:grid-cols-2 xl:grid-cols-4">{permissionGroups.map(group=><fieldset key={group.key} disabled={role.system} className="min-w-0 rounded-xl border p-3"><legend className="px-2 text-sm font-medium text-primary">{t(`adminSettings.${group.key}`)}</legend><div className="flex flex-col gap-1">{group.permissions.map(p=><label key={p} className="flex cursor-pointer items-center gap-3 rounded-lg px-2 py-1.5 text-sm hover:bg-muted/40 has-disabled:cursor-default"><input type="checkbox" className="size-4 shrink-0 accent-primary" checked={draft.permissions.includes(p)} onChange={()=>toggle(p)}/><span>{t(`adminSettings.${p}`)}</span></label>)}</div></fieldset>)}</div>
 {role.system?<p className="flex items-center gap-2 text-xs text-muted-foreground"><LockKeyhole className="size-4"/>{t('adminSettings.protectedRole')}</p>:<div className="flex flex-wrap items-center justify-between gap-3 border-t pt-3"><Button type="button" variant="outline" className="text-destructive" onClick={onDelete}><Trash2/>{t('adminSettings.deleteRole')}</Button><div className="flex items-center gap-3">{status&&<span role="status" className={status==='saved'?'text-xs text-emerald-400':'text-xs text-destructive'}>{t(status==='saved'?'adminSettings.saved':'adminSettings.duplicateRole')}</span>}<Button type="submit">{t('adminSettings.save')}</Button></div></div>}
 </form></CardContent></Card>
}

export function SettingsRolesPage(){
 const {t,i18n}=useTranslation()
 const {user}=useSession()
 const roles=useSettingsPreviewStore(s=>s.roles)
 const players=usePlayerPreviewStore(s=>s.players)
 const remove=useSettingsPreviewStore(s=>s.deleteRole)
 const save=useSettingsPreviewStore(s=>s.saveRole)
 const [id,setId]=useState('Organizer')
 const [create,setCreate]=useState(false)
 const [name,setName]=useState('')
 const [description,setDescription]=useState('')
 const [invalid,setInvalid]=useState(false)
 const [deleting,setDeleting]=useState<Role|null>(null)
 const role=roles.find(r=>r.id===id)??roles[0]
 const n=(v:number)=>formatNumber(v,resolveLanguage(i18n.resolvedLanguage))
 return <div className="flex flex-col gap-4"><div className="flex min-w-0 flex-col gap-3">
 <Card className="border ring-0"><CardHeader><div className="flex items-center justify-between gap-2"><CardTitle>{t('adminSettings.roleList')}</CardTitle><Button size="icon-sm" aria-label={t('adminSettings.createRole')} onClick={()=>{setName('');setDescription('');setInvalid(false);setCreate(true)}}><Plus/></Button></div></CardHeader><CardContent className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4">{roles.map(r=><Button key={r.id} variant="outline" onClick={()=>setId(r.id)} aria-pressed={role.id===r.id} className={'h-auto min-h-16 w-full justify-start gap-3 p-3 text-start '+(role.id===r.id?'border-primary/50 bg-primary/10 text-primary':'')}><ShieldCheck className="size-5 shrink-0"/><span className="flex min-w-0 flex-1 flex-col items-start gap-1"><span className="max-w-full truncate font-medium">{r.name}</span><span className="text-xs font-normal text-muted-foreground">{t(r.system?'adminSettings.systemRole':'adminSettings.customRole')}</span><span className="flex items-center gap-1 text-xs font-normal text-muted-foreground"><UsersRound className="size-3"/>{t('adminSettings.memberCount',{countText:n(players.filter(p=>!p.removed&&p.role===r.id).length)})}</span></span>{role.id===r.id&&<Check className="size-4 shrink-0"/>}</Button>)}</CardContent></Card>
 <RoleEditor key={role.id} role={role} onDelete={()=>setDeleting(role)} onSaved={setId}/>
 </div>
 <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2">{t('adminSettings.permissionCatalog')}<LockKeyhole className="size-4 text-muted-foreground"/></CardTitle><p className="text-xs text-muted-foreground">{t('adminSettings.catalogHint')}</p></CardHeader><CardContent className="grid items-start gap-3 sm:grid-cols-2 xl:grid-cols-4">{permissionGroups.map(g=><div key={g.key} className="rounded-lg border p-3"><h3 className="mb-2 text-sm font-medium text-primary">{t(`adminSettings.${g.key}`)}</h3>{g.permissions.map(p=><div key={p} className="flex items-center gap-2 py-1 text-xs"><LockKeyhole className="size-3 shrink-0 text-muted-foreground"/>{t(`adminSettings.${p}`)}</div>)}</div>)}</CardContent></Card>
 <Dialog open={create} onOpenChange={setCreate}><DialogContent className="dark" dir={i18n.dir()}><DialogHeader><DialogTitle>{t('adminSettings.createRole')}</DialogTitle></DialogHeader><form className="flex flex-col gap-3" onSubmit={e=>{e.preventDefault();if(!user?.roles.includes('Administrator'))return;const newRole:Role={id:crypto.randomUUID(),name,description,system:false,permissions:[]};if(save(newRole,user.name)){setId(newRole.id);setCreate(false)}else setInvalid(true)}}><Label htmlFor="new-role">{t('adminSettings.roleName')}</Label><Input id="new-role" required maxLength={60} value={name} onChange={e=>{setName(e.target.value);setInvalid(false)}}/><Label htmlFor="new-description">{t('adminSettings.roleDescription')}</Label><Textarea id="new-description" maxLength={200} value={description} onChange={e=>setDescription(e.target.value)}/>{invalid&&<p className="text-xs text-destructive">{t('adminSettings.duplicateRole')}</p>}<DialogFooter><Button type="button" variant="outline" onClick={()=>setCreate(false)}>{t('adminSettings.cancel')}</Button><Button type="submit">{t('adminSettings.createRole')}</Button></DialogFooter></form></DialogContent></Dialog>
 <Dialog open={!!deleting} onOpenChange={v=>{if(!v)setDeleting(null)}}><DialogContent className="dark" dir={i18n.dir()}><DialogHeader><DialogTitle>{t('adminSettings.deleteRole')}</DialogTitle><DialogDescription>{t('adminSettings.deleteConfirm',{name:deleting?.name??''})}</DialogDescription></DialogHeader><DialogFooter><Button variant="outline" onClick={()=>setDeleting(null)}>{t('adminSettings.cancel')}</Button><Button variant="destructive" onClick={()=>{if(deleting&&!deleting.system&&user?.roles.includes('Administrator')){remove(deleting.id,user.name);setId('Administrator');setDeleting(null)}}}>{t('adminSettings.deleteRole')}</Button></DialogFooter></DialogContent></Dialog>
 </div>
}
