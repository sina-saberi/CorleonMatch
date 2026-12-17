// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import type { TournamentPreview } from '@/features/tournaments/tournament-preview-data'

export function PlayerHistoryPage(){
 const {t,i18n}=useTranslation()
 const language=resolveLanguage(i18n.resolvedLanguage)
 const [query,setQuery]=useState('')
 const [result,setResult]=useState('all')
 const columns=['tournament','date','map','result','kda','ratingChange'] as const
 type Column=typeof columns[number]
 const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'date',asc:false})
 // TODO(BACKEND_REPORT): no real career-match history endpoint is bound.
 const rows:{cup:TournamentPreview;map:string;i:number;win:boolean;k:number;d:number;a:number}[]=[]
 return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.history')}</CardTitle><div className="flex gap-2"><Input className="max-w-sm" value={query} onChange={e=>setQuery(e.target.value)} placeholder={t('tournaments.search')}/><Select value={result} onValueChange={setResult} dir={language==='fa'?'rtl':'ltr'}><SelectTrigger className="shrink-0 border bg-background dark:bg-background" aria-label={t('profile.result')}><SelectValue/></SelectTrigger><SelectContent><SelectGroup><SelectItem value="all">{t('tournaments.all')}</SelectItem><SelectItem value="win">{t('profile.win')}</SelectItem><SelectItem value="loss">{t('profile.loss')}</SelectItem></SelectGroup></SelectContent></Select></div></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[600px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} label={t(`profile.${key}`)} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='tournament'||key==='map'}))}/>)}</tr></thead><tbody>{rows.map(row=><tr key={row.cup.id+row.i} className="border-b last:border-0"><td className="p-3"><Link className="font-medium hover:text-primary hover:underline" to={'/tournaments/'+row.cup.id+'/matches'}>{row.cup.name}</Link></td><td>{formatDateTime(row.cup.date,language,'shortDate')}</td><td>{row.map}</td><td><span className={row.win?'text-emerald-400':'text-destructive'}>{t(row.win?'profile.win':'profile.loss')}</span></td><td className="tabular-nums">{[row.k,row.d,row.a].map(v=>formatNumber(v,language)).join(' / ')}</td><td className={row.win?'text-emerald-400':'text-destructive'}>—</td></tr>)}</tbody></table>{!rows.length&&<p className="py-8 text-center text-muted-foreground">{t('profile.noMatches')}</p>}</CardContent></Card>
}
