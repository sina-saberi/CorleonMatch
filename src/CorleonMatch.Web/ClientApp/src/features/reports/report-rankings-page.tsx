import { columnPinClassName } from '@/lib/table-column-pinning'
import { ContentState } from '@/components/organisms/content-state'
import { ScrollableChartContainer } from '@/components/molecules/scrollable-chart-container'
import { useState } from 'react'
import { UsersRound, Swords, Crosshair, TrendingUp, Search } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { LineChart, Line, XAxis, YAxis, CartesianGrid, BarChart, Bar } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { Input } from '@/components/ui/input'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { useOutletContext } from 'react-router-dom'
import { compareMetric, sumAvailable, rankPlayers, type ReportMatch } from './report-data'

const columns=['rank','player','matches','wins','kills','deaths','averageKills','kd','winRate','rating','change'] as const
type Column=typeof columns[number]
const colors=['var(--primary)','#60a5fa','#34d399']

export function ReportRankingsPage(){
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const matches=useOutletContext<ReportMatch[]>()
  const ranked=rankPlayers(matches)
  const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'rank',asc:true})
  const [query,setQuery]=useState('')
  const n=(v:number|null,digits=0)=>v==null?'—':formatNumber(v,language,{minimumFractionDigits:digits,maximumFractionDigits:digits})
  const pct=(v:number|null)=>v==null?'—':formatNumber(v,language,{style:'percent'})
  const totalKills=sumAvailable(ranked.map(p=>p.kills))
  const totalRating=sumAvailable(ranked.map(p=>p.rating))
  const averageRating=totalRating==null?null:totalRating/ranked.filter(p=>p.rating!=null).length
  const metrics=[{key:'activePlayers',icon:UsersRound,value:ranked.length},{key:'totalMatches',icon:Swords,value:matches.length},{key:'totalKills',icon:Crosshair,value:totalKills},{key:'averageRating',icon:TrendingUp,value:averageRating}] as const
  const partial=ranked.some(p=>p.ratingMaps<p.matches||p.killsMaps<p.matches)
  const top=ranked.filter(p=>p.rank!=null).slice(0,3)
  const progress=matches.map((match,i)=>({match:n(i+1),date:formatDateTime(match.date,language,'shortDate'),...Object.fromEntries(top.map((p,j)=>['p'+j,match.players.find(e=>e.player.id===p.player.id)?.rating??null]))}))
  const config=Object.fromEntries(top.map((p,i)=>['p'+i,{label:p.player.name,color:colors[i]}])) satisfies ChartConfig
  const performance=ranked.slice(0,8).map(p=>({name:p.name,kills:p.kills,deaths:p.deaths}))
  const performanceConfig={kills:{label:t('reports.kills'),color:'var(--primary)'},deaths:{label:t('reports.deaths'),color:'#64748b'}} satisfies ChartConfig
  const rows=ranked.filter(p=>p.name.toLocaleLowerCase().includes(query.trim().toLocaleLowerCase())).sort((a,b)=>{
    const x=sort.key==='player'?a.name:a[sort.key],y=sort.key==='player'?b.name:b[sort.key]
    return compareMetric(x,y,sort.asc)
  })
  return <div className="flex min-w-0 flex-col gap-4">
    {partial&&<p className="text-sm text-muted-foreground" role="status">{t('reports.availableHistory')}</p>}
    <div className="grid grid-cols-2 gap-3 xl:grid-cols-4">{metrics.map(({key,icon:Icon,value})=><Card key={key} className="min-w-0 gap-2 border p-4 ring-0"><div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground sm:text-sm">{t(`reports.${key}`)}</span><Icon className="size-5 shrink-0 text-primary"/></div><strong className="text-2xl tabular-nums sm:text-3xl">{n(value,key==='averageRating'?2:0)}</strong></Card>)}</div>
    {!ranked.length?<ContentState mode="empty" message={t('reports.noResults')} />:<>
      <section className="grid gap-3 md:grid-cols-3">{top.map((p,i)=><Card key={p.player.id} className="gap-3 border ring-0 p-4"><div className="flex items-center justify-between gap-2"><span className="text-xs font-medium text-muted-foreground">{t(i===0?'reports.rankOne':i===1?'reports.rankTwo':'reports.rankThree')}</span><span className="flex size-8 items-center justify-center rounded-lg border border-primary/25 bg-primary/10 font-bold text-primary">#{n(p.rank)}</span></div><PlayerIdentity name={p.name} playerId={p.player.id} avatar={p.player.avatar}/><div className="grid grid-cols-3 gap-2 border-t pt-3"><div><p className="text-xs text-muted-foreground">{t('reports.rating')}</p><strong className="text-lg tabular-nums text-primary">{n(p.rating,2)}</strong></div><div><p className="text-xs text-muted-foreground">{t('reports.kd')}</p><strong className="text-lg tabular-nums">{n(p.kd,2)}</strong></div><div><p className="text-xs text-muted-foreground">{t('reports.winRate')}</p><strong className="text-lg tabular-nums">{pct(p.winRate)}</strong></div></div></Card>)}</section>
      <div className="grid min-w-0 gap-3 xl:grid-cols-2">
        <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.ratingProgression')}</CardTitle></CardHeader><CardContent><div className="mb-3 flex flex-wrap gap-3">{top.map((p,i)=><span key={p.player.id} className="flex items-center gap-2 text-xs"><span className={['size-2 rounded-full bg-primary','size-2 rounded-full bg-blue-400','size-2 rounded-full bg-emerald-400'][i]}/>{p.name}</span>)}</div><ChartContainer config={config} className="h-60 w-full aspect-auto" dir="ltr"><LineChart data={progress} accessibilityLayer margin={{left:0,right:12}}><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="match" axisLine={false} tickLine={false}/><YAxis width="auto" tickFormatter={v=>n(v,2)} domain={['auto','auto']} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent labelFormatter={(_,payload)=>payload[0]?.payload.date} formatter={(value,name)=>[n(Number(value),2),config[String(name)]?.label]}/>}/>{top.map((p,i)=><Line key={p.player.id} dataKey={'p'+i} stroke={colors[i]} strokeWidth={2} dot={{r:3}} connectNulls={false}/>)}</LineChart></ChartContainer></CardContent></Card>
        <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.performance')}</CardTitle></CardHeader><CardContent><div className="mb-3 flex gap-3 text-xs"><span className="flex items-center gap-2"><span className="size-2 rounded-full bg-primary"/>{t('reports.kills')}</span><span className="flex items-center gap-2"><span className="size-2 rounded-full bg-slate-500"/>{t('reports.deaths')}</span></div><ScrollableChartContainer categoryCount={performance.length} seriesCount={2} config={performanceConfig} className="h-60 w-full aspect-auto" dir="ltr"><BarChart data={performance} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="name" tick={{fontSize:10}} axisLine={false} tickLine={false}/><YAxis width="auto" tickFormatter={v=>n(v)} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent formatter={(value,name)=>[n(Number(value)),performanceConfig[name as keyof typeof performanceConfig]?.label]}/>}/><Bar dataKey="kills" fill="var(--primary)" radius={[4,4,0,0]}/><Bar dataKey="deaths" fill="#64748b" radius={[4,4,0,0]}/></BarChart></ScrollableChartContainer></CardContent></Card>
      </div>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.leaderboard')}</CardTitle><div className="relative max-w-sm"><Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"/><Input type="search" className="ps-9" value={query} onChange={e=>setQuery(e.target.value)} placeholder={t('reports.search')} aria-label={t('reports.search')}/></div></CardHeader><CardContent><div className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[900px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} pin={key==='player'?'start':key==='rating'?'end':undefined} label={t(`reports.${key}`)} className={key==='player'?'text-start':'text-center'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='rank'||key==='player'}))}/>)}</tr></thead><tbody>{rows.map(p=><tr key={p.player.id} className="border-b last:border-0"><td className="p-2 text-center font-medium tabular-nums">{n(p.rank)}</td><td className={columnPinClassName('start', 'p-2')}><PlayerIdentity className="max-md:max-w-36" name={p.name} playerId={p.player.id} avatar={p.player.avatar}/></td>{([p.matches,p.wins,p.kills,p.deaths] as const).map((v,i)=><td key={i} className="text-center tabular-nums">{n(v)}</td>)}<td className="text-center tabular-nums">{n(p.averageKills)}</td><td className="text-center tabular-nums">{n(p.kd,2)}</td><td className="text-center tabular-nums">{pct(p.winRate)}</td><td className={columnPinClassName('end', 'text-center font-semibold tabular-nums text-primary')}>{n(p.rating,2)}{p.ratingMaps<p.matches&&<span className="block text-xs font-normal text-muted-foreground">{t('reports.metricMaps',{covered:n(p.ratingMaps),total:n(p.matches)})}</span>}</td><td className={'text-center tabular-nums '+(p.change==null?'text-muted-foreground':p.change>=0?'text-emerald-400':'text-destructive')}>{p.change!=null&&p.change>0?'+':''}{n(p.change,2)}</td></tr>)}</tbody></table></div>{!rows.length&&<ContentState mode="empty" message={t('reports.noResults')} />}</CardContent></Card>
    </>}
  </div>
}
