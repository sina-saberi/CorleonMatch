// TODO(BACKEND_REPORT): this report remains empty until real report data is bound. Cross-tournament official rankings, economy, weapon and chemistry aggregates are unavailable; do not treat these values as match results. Live draft map results are bound in tournament-matches-page and tournament-statistics-page.
import { useState } from 'react'
import { Coins, Wallet, Target, TrendingUp } from 'lucide-react'
import { useOutletContext } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { BarChart, Bar, CartesianGrid, XAxis, YAxis, PieChart, Pie, Cell } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from '@/components/ui/chart'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { ReportMatch } from './report-data'
import { economyReport } from './report-economy-data'

const columns=['player','rounds','spending','averagePurchase','kills','costPerKill','roundWinRate'] as const
type Column=typeof columns[number]
const colors=['var(--primary)','#60a5fa','#34d399','#a78bfa','#94a3b8']
const dots=['bg-primary','bg-blue-400','bg-emerald-400','bg-violet-400','bg-slate-400']

export function ReportEconomyPage(){
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const matches=useOutletContext<ReportMatch[]>()
  const report=economyReport(matches)
  const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'costPerKill',asc:true})
  const n=(v:number)=>formatNumber(v,language,{maximumFractionDigits:0})
  const money=(v:number|null)=>v===null?'—': '$'+n(v)
  const pct=(v:number)=>formatNumber(v,language,{style:'percent',maximumFractionDigits:1})
  const total=report.total
  const categories=report.categories.map((c,i)=>({...c,name:t(`reports.${c.key}`),color:colors[i],dot:dots[i]})).filter(c=>c.spending>0)
  const config={spending:{label:t('reports.spending'),color:'var(--primary)'}} satisfies ChartConfig
  const history=report.matches.map((m,i)=>({...m,label:n(i+1)+' · '+m.map}))
  const rows=[...report.players].sort((a,b)=>{
    const x=sort.key==='player'?a.name:a[sort.key],y=sort.key==='player'?b.name:b[sort.key]
    if(x===null||y===null)return x===y?0:x===null?1:-1
    return (typeof x==='string'?x.localeCompare(String(y),language):x-Number(y))*(sort.asc?1:-1)
  })
  const summary=[{key:'totalSpending',icon:Coins,value:money(total.spending)},{key:'averagePurchase',icon:Wallet,value:money(total.averagePurchase)},{key:'costPerKill',icon:Target,value:money(total.costPerKill)},{key:'ecoWinRate',icon:TrendingUp,value:pct(report.types[0].roundWinRate)}] as const
  if(!total.rounds)return <Card className="border ring-0"><CardContent className="flex flex-col items-center gap-3 py-12 text-muted-foreground"><Coins className="size-9"/>{t('reports.noResults')}</CardContent></Card>
  return <div className="flex min-w-0 flex-col gap-4">
    <div className="grid grid-cols-2 gap-3 xl:grid-cols-4">{summary.map(({key,icon:Icon,value})=><Card key={key} className="min-w-0 gap-2 border p-4 ring-0"><div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground sm:text-sm">{t(`reports.${key}`)}</span><Icon className="size-5 shrink-0 text-primary"/></div><strong className="truncate text-xl tabular-nums sm:text-2xl">{value}</strong></Card>)}</div>
    <div className="grid min-w-0 gap-3 xl:grid-cols-2">
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.spendingDistribution')}</CardTitle></CardHeader><CardContent><div className="grid items-center gap-3 sm:grid-cols-2"><ChartContainer config={config} className="h-56 w-full aspect-auto" dir="ltr"><PieChart accessibilityLayer><Pie data={categories} nameKey="name" dataKey="spending" innerRadius="58%" outerRadius="88%" paddingAngle={2} stroke="none">{categories.map(c=><Cell key={c.key} fill={c.color}/>)}</Pie><ChartTooltip content={<ChartTooltipContent formatter={(v,name)=>[money(Number(v)),String(name)]}/>}/></PieChart></ChartContainer><div className="flex flex-col gap-3">{categories.map(c=><div key={c.key} className="flex items-center gap-2 text-sm"><span className={'size-2.5 shrink-0 rounded-full '+c.dot}/><span className="flex-1">{c.name}</span><strong className="tabular-nums">{pct(c.spending/total.spending)}</strong></div>)}</div></div></CardContent></Card>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.spendingByMatch')}</CardTitle></CardHeader><CardContent><ChartContainer config={config} className="h-56 w-full aspect-auto" dir="ltr"><BarChart data={history} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="label" tick={{fontSize:10}} axisLine={false} tickLine={false}/><YAxis width={72} tickFormatter={v=>money(v)} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent formatter={v=>[money(Number(v)),t('reports.spending')]}/>}/><Bar dataKey="spending" fill="var(--primary)" radius={[4,4,0,0]} maxBarSize={64}/></BarChart></ChartContainer></CardContent></Card>
    </div>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('reports.roundEconomy')}</CardTitle></CardHeader><CardContent className="grid gap-3 md:grid-cols-3">{report.types.map((v,i)=><div key={v.key} className="flex flex-col gap-3 rounded-xl border bg-background/30 p-4"><div className="flex items-center justify-between"><strong>{t(`reports.${v.key}`)}</strong><span className="text-xs text-muted-foreground">{n(v.rounds)} {t('reports.rounds')}</span></div><div className="flex items-end justify-between"><span className="text-xs text-muted-foreground">{t('reports.roundWinRate')}</span><strong className="text-2xl tabular-nums">{pct(v.roundWinRate)}</strong></div><progress aria-label={t('reports.roundWinRate')} value={v.roundWinRate} max={1} className={'h-2 w-full appearance-none overflow-hidden rounded-full bg-muted [&::-webkit-progress-bar]:bg-muted '+['[&::-webkit-progress-value]:bg-blue-400 [&::-moz-progress-bar]:bg-blue-400','[&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary','[&::-webkit-progress-value]:bg-emerald-400 [&::-moz-progress-bar]:bg-emerald-400'][i]}/><div className="grid grid-cols-2 gap-2 border-t pt-3"><div><p className="text-xs text-muted-foreground">{t('reports.averagePurchase')}</p><strong className="tabular-nums">{money(v.averagePurchase)}</strong></div><div><p className="text-xs text-muted-foreground">{t('reports.costPerKill')}</p><strong className="tabular-nums">{money(v.costPerKill)}</strong></div></div></div>)}</CardContent></Card>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.economyLeaderboard')}</CardTitle></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[780px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} label={t(`reports.${key}`)} className={key==='player'?'text-start':'text-center'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='player'||key==='costPerKill'}))}/>)}</tr></thead><tbody>{rows.map(p=><tr key={p.player.id} className="border-b last:border-0"><td className="p-2"><PlayerIdentity name={p.name} playerId={p.player.id} avatar={p.player.avatar}/></td><td className="text-center tabular-nums">{n(p.rounds)}</td><td className="text-center tabular-nums">{money(p.spending)}</td><td className="text-center tabular-nums">{money(p.averagePurchase)}</td><td className="text-center tabular-nums">{n(p.kills)}</td><td className="text-center font-medium tabular-nums text-primary">{money(p.costPerKill)}</td><td className="text-center tabular-nums">{pct(p.roundWinRate)}</td></tr>)}</tbody></table></CardContent></Card>
  </div>
}
