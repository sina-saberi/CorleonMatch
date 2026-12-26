import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { ContentState } from '@/components/organisms/content-state'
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
import { mapCatalog } from '@/constants/game-catalog'
import { compareMetric } from '@/features/reports/report-data'
import { usePlayerProfile } from './player-profile-context'

const columns=['tournament','date','map','result','kda','mapRating'] as const
type Column=typeof columns[number]

export function PlayerHistoryPage(){
  const {t,i18n}=useTranslation()
  const {matches,reportsAvailable,reportsError}=usePlayerProfile()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const [query,setQuery]=useState('')
  const [result,setResult]=useState('all')
  const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'date',asc:false})
  const rows=matches.map(match=>{
    const player=match.players[0]
    const outcome:'draw'|'win'|'loss'=match.alpha===match.bravo?'draw':player.wins?'win':'loss'
    return {match,player,tournament:match.tournamentName,date:match.date,map:mapCatalog.find(m=>m.id===match.map)?.name??match.map,result:outcome,kda:player.kills,mapRating:player.rating}
  }).filter(row=>(result==='all'||row.result===result)&&[row.tournament,row.map].some(v=>v.toLocaleLowerCase().includes(query.trim().toLocaleLowerCase())))
    .sort((a,b)=>compareMetric(a[sort.key],b[sort.key],sort.asc)||a.match.id.localeCompare(b.match.id))
  const number=(v:number|null,digits=0)=>v==null?'—':formatNumber(v,language,{minimumFractionDigits:digits,maximumFractionDigits:digits})
  return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.history')}</CardTitle><StatisticExplanation label={t('states.help')} explanation={t('profile.historyDateNote')} /><div className="flex gap-2"><Input className="max-w-sm" value={query} onChange={e=>setQuery(e.target.value)} placeholder={t('tournaments.search')} aria-label={t('tournaments.search')}/><Select value={result} onValueChange={setResult} dir={language==='fa'?'rtl':'ltr'}><SelectTrigger className="shrink-0 border bg-background dark:bg-background" aria-label={t('profile.result')}><SelectValue/></SelectTrigger><SelectContent><SelectGroup><SelectItem value="all">{t('tournaments.all')}</SelectItem><SelectItem value="win">{t('profile.win')}</SelectItem><SelectItem value="loss">{t('profile.loss')}</SelectItem><SelectItem value="draw">{t('matchResults.draw')}</SelectItem></SelectGroup></SelectContent></Select></div></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[600px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} label={t(`profile.${key}`)} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='tournament'||key==='map'||key==='result'}))}/>)}</tr></thead><tbody>{rows.map(row=><tr key={row.match.id} className="border-b last:border-0"><td className="p-3"><Link className="font-medium hover:text-primary hover:underline" to={'/tournaments/'+row.match.tournament+'/matches'}>{row.tournament}</Link></td><td>{formatDateTime(row.date,language,'shortDate')}</td><td>{row.map}</td><td><span className={row.result==='win'?'text-emerald-400':row.result==='loss'?'text-destructive':'text-muted-foreground'}>{t(row.result==='draw'?'matchResults.draw':`profile.${row.result}`)}</span></td><td className="tabular-nums">{[row.player.kills,row.player.deaths,row.player.assists].map(v=>number(v)).join(' / ')}</td><td className="font-medium tabular-nums text-primary">{number(row.mapRating,2)}</td></tr>)}</tbody></table>{!rows.length&&<ContentState mode={reportsError?'error':reportsAvailable?'empty':'loading'} message={t(reportsError?'common.connectionError':reportsAvailable?'profile.noMatches':'common.loading')} />}</CardContent></Card>
}
