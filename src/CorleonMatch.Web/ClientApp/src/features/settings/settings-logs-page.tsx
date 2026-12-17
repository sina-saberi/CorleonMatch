// TODO(BACKEND_BINDING): settings, permissions, audit and Telegram controls on this page still use local preview state. They are outside the bot-match execution/reporting path and do not configure backend services.
import { useState } from 'react'
import { Search, ScrollText, ChevronLeft, ChevronRight, Eye, RotateCcw } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from '@/components/ui/dialog'
import { LocalizedDatePicker } from '@/components/molecules/localized-date-picker'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import moment from 'moment'
import { useSettingsPreviewStore, type AuditEntry } from './settings-preview-store'

const actions=['created','updated','deleted','configured'] as const
const resources=['roleResource','telegramResource','playerResource','tournamentResource'] as const
const columns=['timestamp','actor','action','resource'] as const
type Column=typeof columns[number]
const pageSize=10
export function SettingsLogsPage(){
 const {t,i18n}=useTranslation()
 const language=resolveLanguage(i18n.resolvedLanguage)
 const logs=useSettingsPreviewStore(s=>s.logs)
 const [query,setQuery]=useState('')
 const [action,setAction]=useState('all')
 const [resource,setResource]=useState('all')
 const [from,setFrom]=useState('')
 const [to,setTo]=useState('')
 const [page,setPage]=useState(0)
 const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'timestamp',asc:false})
 const [selected,setSelected]=useState<AuditEntry|null>(null)
 const n=(v:number)=>formatNumber(v,language)
 const rows=logs.filter(l=>(action==='all'||l.action===action)&&(resource==='all'||l.resource===resource)&&(!from||moment(l.date).isSameOrAfter(moment(from,'YYYY-MM-DD').startOf('day')))&&(!to||moment(l.date).isSameOrBefore(moment(to,'YYYY-MM-DD').endOf('day')))&&[l.actor,l.target,t(`adminSettings.${l.action}`),t(`adminSettings.${l.resource}`)].some(v=>v.toLowerCase().includes(query.trim().toLowerCase()))).sort((a,b)=>{
 const value=(e:AuditEntry)=>sort.key==='timestamp'?e.date:sort.key==='actor'?e.actor:sort.key==='action'?t(`adminSettings.${e.action}`):t(`adminSettings.${e.resource}`)+e.target
 return value(a).localeCompare(value(b),language)*(sort.asc?1:-1)
 })
 const pages=Math.max(1,Math.ceil(rows.length/pageSize)),current=Math.min(page,pages-1)
 const filter=(value:string,onChange:(v:string)=>void,items:readonly (typeof actions[number]|typeof resources[number])[],label:string)=><Select value={value} dir={i18n.dir()} onValueChange={v=>{onChange(v);setPage(0)}}><SelectTrigger className="w-full" aria-label={label}><SelectValue/></SelectTrigger><SelectContent><SelectGroup><SelectItem value="all">{label}</SelectItem>{items.map(k=><SelectItem key={k} value={k}>{t(`adminSettings.${k}`)}</SelectItem>)}</SelectGroup></SelectContent></Select>
 return <Card className="min-w-0 border ring-0"><CardHeader><div className="flex items-center justify-between"><CardTitle className="flex items-center gap-2"><ScrollText className="size-5 text-primary"/>{t('adminSettings.logs')}</CardTitle><span className="text-xs text-muted-foreground">{t('adminSettings.readOnly')}</span></div></CardHeader><CardContent className="flex flex-col gap-4">
 <div className="grid gap-3 md:grid-cols-3"><div className="relative"><Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"/><Input type="search" className="ps-9" placeholder={t('adminSettings.searchLogs')} aria-label={t('adminSettings.searchLogs')} value={query} onChange={e=>{setQuery(e.target.value);setPage(0)}}/></div>{filter(action,setAction,actions,t('adminSettings.allActions'))}{filter(resource,setResource,resources,t('adminSettings.allResources'))}</div>
 <div className="grid items-end gap-3 sm:grid-cols-3"><div className="flex flex-col gap-2"><Label htmlFor="audit-from">{t('adminSettings.dateFrom')}</Label><LocalizedDatePicker id="audit-from" value={from} onChange={v=>{setFrom(v);setPage(0)}}/></div><div className="flex flex-col gap-2"><Label htmlFor="audit-to">{t('adminSettings.dateTo')}</Label><LocalizedDatePicker id="audit-to" value={to} min={from} onChange={v=>{setTo(v);setPage(0)}}/></div><Button variant="outline" className="h-9" onClick={()=>{setQuery('');setAction('all');setResource('all');setFrom('');setTo('');setPage(0)}}><RotateCcw/>{t('adminSettings.clear')}</Button></div>
 <div className="overflow-x-auto"><table className="w-full min-w-[640px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} label={t(`adminSettings.${key}`)} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>{setSort(old=>({key,asc:old.key===key?!old.asc:key!=='timestamp'}));setPage(0)}}/>)}<th className="p-2 text-end">{t('adminSettings.details')}</th></tr></thead><tbody>{rows.slice(current*pageSize,(current+1)*pageSize).map(l=><tr key={l.id} className="border-b last:border-0"><td className="p-3 tabular-nums">{formatDateTime(l.date,language,'dateTime')}</td><td className="p-3">{l.actor}</td><td className="p-3"><span className={'rounded-md px-2 py-1 text-xs '+(l.action==='deleted'?'bg-destructive/10 text-destructive':l.action==='created'?'bg-emerald-500/10 text-emerald-400':'bg-primary/10 text-primary')}>{t(`adminSettings.${l.action}`)}</span></td><td className="p-3"><p>{l.target}</p><p className="text-xs text-muted-foreground">{t(`adminSettings.${l.resource}`)}</p></td><td className="p-2 text-end"><Button size="icon-sm" variant="ghost" aria-label={t('adminSettings.showDetails')} onClick={()=>setSelected(l)}><Eye/></Button></td></tr>)}</tbody></table></div>
 {!rows.length&&<div className="flex flex-col items-center gap-3 py-12 text-muted-foreground"><ScrollText className="size-9"/>{t('adminSettings.noLogs')}</div>}
 <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-3"><span className="text-xs text-muted-foreground">{t('adminSettings.count',{countText:n(rows.length)})}</span><div className="flex items-center gap-2"><Button variant="outline" size="icon-sm" disabled={!current} aria-label={t('adminSettings.previous')} onClick={()=>setPage(current-1)}><ChevronLeft className="rtl:rotate-180"/></Button><span className="text-xs tabular-nums">{n(current+1)} / {n(pages)}</span><Button variant="outline" size="icon-sm" disabled={current+1>=pages} aria-label={t('adminSettings.next')} onClick={()=>setPage(current+1)}><ChevronRight className="rtl:rotate-180"/></Button></div></div>
 <Dialog open={!!selected} onOpenChange={v=>{if(!v)setSelected(null)}}><DialogContent className="dark max-h-[85vh] overflow-y-auto sm:max-w-3xl" dir={i18n.dir()}><DialogHeader><DialogTitle>{t('adminSettings.details')}</DialogTitle><DialogDescription>{selected&&selected.actor+' · '+formatDateTime(selected.date,language,'dateTime')}</DialogDescription></DialogHeader>{selected&&<><div className="flex flex-wrap items-center gap-2"><strong>{selected.target}</strong><span className="text-muted-foreground">{t(`adminSettings.${selected.action}`)}</span></div><div className="grid min-w-0 gap-3 sm:grid-cols-2">{(['before','after'] as const).map(key=><div key={key} className="min-w-0 rounded-lg border p-3"><h3 className="mb-2 font-medium">{t(`adminSettings.${key}`)}</h3><pre dir="ltr" className="max-h-64 overflow-auto whitespace-pre-wrap break-all text-xs text-muted-foreground">{selected[key]||'—'}</pre></div>)}</div></>}</DialogContent></Dialog>
 </CardContent></Card>
}
