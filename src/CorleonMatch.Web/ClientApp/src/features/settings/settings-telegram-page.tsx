import { useState, type ReactNode, type FormEvent } from 'react'
import { Bot, Send, Network, Bell, MessageSquare, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useSession } from '@/features/auth/auth-queries'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Textarea } from '@/components/ui/textarea'
import { useSettingsPreviewStore, type TelegramConfig } from './settings-preview-store'

function ConfigSection({title,icon,children,onSave}:{title:string;icon:ReactNode;children:ReactNode;onSave:()=>void}){
 const {t}=useTranslation()
 const [saved,setSaved]=useState(false)
 const submit=(e:FormEvent)=>{e.preventDefault();onSave();setSaved(true)}
 return <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2">{icon}{title}</CardTitle></CardHeader><CardContent><form onSubmit={submit} onChange={()=>setSaved(false)} className="mx-auto flex w-full max-w-xl flex-col gap-4">{children}<div className="flex flex-wrap items-center justify-end gap-3 border-t pt-3">{saved&&<span role="status" className="me-auto text-sm text-emerald-400">{t('adminSettings.saved')}</span>}<Button type="submit">{t('adminSettings.save')}</Button></div></form></CardContent></Card>
}
export function SettingsTelegramPage(){
 const {t}=useTranslation()
 const {user}=useSession()
 const config=useSettingsPreviewStore(s=>s.telegram)
 const save=useSettingsPreviewStore(s=>s.saveTelegram)
 const [draft,setDraft]=useState(config)
 const update=<K extends keyof TelegramConfig>(key:K,value:TelegramConfig[K])=>setDraft(v=>({...v,[key]:value}))
 const submit=(keys:(keyof TelegramConfig)[])=>{if(user?.roles.includes('Administrator'))save(Object.fromEntries(keys.map(k=>[k,draft[k]])),user.name)}
 const field=(key:'chatId'|'topicId'|'proxyUrl')=><div className="flex flex-col gap-2"><Label htmlFor={key}>{t(`adminSettings.${key}`)}</Label><Input id={key} dir="ltr" value={draft[key]} onChange={e=>update(key,e.target.value)} maxLength={200} disabled={key==='proxyUrl'&&!draft.proxyEnabled} placeholder={key==='proxyUrl'?'socks5://127.0.0.1:10808':key==='chatId'?'-100…':''} pattern={key==='chatId'?'-?[0-9]+':key==='topicId'?'[0-9]+':undefined}/></div>
 const toggle=(key:'proxyEnabled'|'announce'|'polls'|'results'|'highlights')=><label key={key} className="flex items-center justify-between gap-3 rounded-lg border p-3 text-sm"><span>{t(`adminSettings.${key}`)}</span><input type="checkbox" className="size-4 shrink-0 accent-primary" checked={draft[key]} onChange={e=>update(key,e.target.checked)}/></label>
 return <div className="flex min-w-0 flex-col gap-3">
 <Card className="border ring-0"><CardHeader><div className="flex flex-wrap items-center justify-between gap-2"><CardTitle className="flex items-center gap-2"><Bot className="size-5 text-primary"/>{t('adminSettings.bot')}</CardTitle><span className="flex items-center gap-2 text-xs text-muted-foreground"><span className="size-2 rounded-full bg-muted-foreground"/>{t('adminSettings.notConnected')}</span></div></CardHeader><CardContent><div className="mx-auto flex w-full max-w-xl flex-col gap-3"><Label htmlFor="bot-token">{t('adminSettings.token')}</Label><Input id="bot-token" type="password" autoComplete="off" disabled placeholder="••••••••••••••••"/><p className="flex items-center gap-2 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0"/>{t('adminSettings.botTokenPending')}</p><div className="flex flex-wrap justify-end gap-2"><Button disabled variant="outline">{t('adminSettings.testConnection')}</Button><Button disabled>{t('adminSettings.save')}</Button></div></div></CardContent></Card>
 <ConfigSection title={t('adminSettings.group')} icon={<Send className="size-5 text-primary"/>} onSave={()=>submit(['chatId','topicId'])}>{field('chatId')}{field('topicId')}<Button type="button" disabled variant="outline" className="self-start" title={t('adminSettings.backendRequired')}>{t('adminSettings.testMessage')}</Button></ConfigSection>
 <ConfigSection title={t('adminSettings.proxy')} icon={<Network className="size-5 text-primary"/>} onSave={()=>submit(['proxyEnabled','proxyUrl'])}>{toggle('proxyEnabled')}{field('proxyUrl')}</ConfigSection>
 <ConfigSection title={t('adminSettings.announcements')} icon={<Bell className="size-5 text-primary"/>} onSave={()=>submit(['announce','polls','results','highlights'])}>{(['announce','polls','results','highlights'] as const).map(toggle)}</ConfigSection>
 <ConfigSection title={t('adminSettings.templates')} icon={<MessageSquare className="size-5 text-primary"/>} onSave={()=>submit(['announcementTemplate','pollTemplate','resultsTemplate'])}>{(['announcementTemplate','pollTemplate','resultsTemplate'] as const).map(key=><div key={key} className="flex flex-col gap-2"><Label htmlFor={key}>{t(`adminSettings.${key}`)}</Label><Textarea id={key} className="min-h-24" value={draft[key]} maxLength={2000} onChange={e=>update(key,e.target.value)}/><p className="text-xs text-muted-foreground">{t('adminSettings.templateVariables',{variables:key==='resultsTemplate'?'{tournament}, {winner}, {score}':key==='pollTemplate'?'{tournament}, {date}':'{tournament}, {date}, {maps}'})}</p></div>)}</ConfigSection>
 </div>
}
