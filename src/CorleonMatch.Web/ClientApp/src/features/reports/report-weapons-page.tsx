import { useState } from 'react'
import { Crosshair, Target, TrendingUp, Search, Trophy, UsersRound } from 'lucide-react'
import { useOutletContext } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { BarChart, Bar, CartesianGrid, XAxis, YAxis, PieChart, Pie, Cell } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { ChartContainer, ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { weaponCategories } from '@/features/tournaments/tournament-catalog'
import { compareMetric, type ReportMatch } from './report-data'
import { weaponReport } from './report-weapon-data'

const playerMetrics = ['kills', 'shots', 'hits', 'accuracy', 'headshots', 'killsPer100Shots'] as const
const weaponMetrics = [...playerMetrics, 'killShare', 'users'] as const
const columns = ['weapon', ...weaponMetrics] as const
const playerColumns = ['player', ...playerMetrics] as const
type Column=typeof columns[number]
type PlayerColumn=typeof playerColumns[number]
const colors=['var(--primary)','#60a5fa','#34d399','#a78bfa','#f472b6','#94a3b8']
const dotClasses=['bg-primary','bg-blue-400','bg-emerald-400','bg-violet-400','bg-pink-400','bg-slate-400']

export function ReportWeaponsPage(){
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const matches=useOutletContext<ReportMatch[]>()
  const all=weaponReport(matches)
  const [category,setCategory]=useState('all')
  const [query,setQuery]=useState('')
  const [selectedId,setSelectedId]=useState('')
  const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'kills',asc:false})
  const [playerSort,setPlayerSort]=useState<{key:PlayerColumn;asc:boolean}>({key:'kills',asc:false})
  const n=(v:number|null,digits=0)=>v==null?'—':formatNumber(v,language,{minimumFractionDigits:digits,maximumFractionDigits:digits})
  const pct=(v:number|null)=>v==null?'—':formatNumber(v,language,{style:'percent',maximumFractionDigits:1})
  const display=(key:Column|PlayerColumn,v:number|null)=>v==null?'—':key==='accuracy'||key==='headshots'||key==='killShare'?pct(v):n(v,key==='killsPer100Shots'?1:0)
  const filtered=all.filter(w=>(category==='all'||w.category===category)&&w.name.toLowerCase().includes(query.trim().toLowerCase()))
  const rows=[...filtered].sort((a,b)=>{
    const x=a[sort.key],y=b[sort.key]
    return compareMetric(x,y,sort.asc)
  })
  const total=all.reduce((sum,w)=>sum+w.kills,0)
  const categories=weaponCategories.map((key,i)=>({key,name:t(`weapons.${key}`),kills:all.filter(w=>w.category===key).reduce((sum,w)=>sum+w.kills,0),color:colors[i],dot:dotClasses[i]})).filter(c=>c.kills>0)
  const mostAccurate = all.filter(weapon => weapon.accuracy != null)
    .sort((a, b) => compareMetric(a.accuracy, b.accuracy, false))[0]
  const leaders = [
    { key: 'mostPopular', weapon: all[0], metric: 'kills', icon: Crosshair },
    mostAccurate
      ? { key: 'mostAccurate', weapon: mostAccurate, metric: 'accuracy', icon: Target } as const
      : { key: 'mostWeaponUsers', weapon: [...all].sort((a, b) => b.users - a.users)[0], metric: 'users', icon: UsersRound } as const,
    { key: 'highestHeadshots', weapon: [...all].sort((a, b) => compareMetric(a.headshots, b.headshots, false))[0], metric: 'headshots', icon: TrendingUp },
  ] as const
  const config={kills:{label:t('reports.kills'),color:'var(--primary)'}} satisfies ChartConfig
  const selected=all.find(w=>w.id===selectedId)??all[0]
  const specialists=selected?[...selected.players].sort((a,b)=>{
    const x=playerSort.key==='player'?a.name:a[playerSort.key],y=playerSort.key==='player'?b.name:b[playerSort.key]
    return compareMetric(x,y,playerSort.asc)
  }):[]
  const choose=(id:string)=>{setSelectedId(id);setPlayerSort({key:'kills',asc:false})}
  if(!all.length)return <Card className="border ring-0"><CardContent className="flex flex-col items-center gap-3 py-12 text-muted-foreground"><Crosshair className="size-9"/><p className="text-sm">{t('reports.noWeaponResults')}</p></CardContent></Card>
  return <div className="flex min-w-0 flex-col gap-4">
    <p className="text-xs text-muted-foreground">{t('reports.weaponAccuracyCoverage', { covered: n(all[0].covered), total: n(all[0].total) })}</p>
    <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
      {leaders.map(({key,weapon,metric,icon:Icon})=>weapon&&<Card key={key} className="min-w-0 gap-3 border p-4 ring-0"><div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground sm:text-sm">{t(`reports.${key}`)}</span><Icon className="size-5 shrink-0 text-primary"/></div><div className="flex min-w-0 items-center gap-3"><img src={weapon.image} alt="" className="h-10 w-24 shrink-0 object-contain opacity-85"/><div className="min-w-0"><p className="truncate text-sm font-medium" dir="auto">{weapon.name}</p><strong className="text-xl tabular-nums text-primary">{display(metric,weapon[metric])}</strong></div></div></Card>)}
      <Card className="min-w-0 gap-3 border p-4 ring-0"><div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground sm:text-sm">{t('reports.weaponVariety')}</span><Crosshair className="size-5 text-primary"/></div><strong className="text-3xl tabular-nums">{n(all.length)}</strong><p className="text-xs text-muted-foreground">{t('reports.totalKills')}: {n(total)}</p></Card>
    </div>
    <div className="grid min-w-0 gap-3 xl:grid-cols-2">
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.killDistribution')}</CardTitle></CardHeader><CardContent><ChartContainer config={config} className="h-64 w-full aspect-auto" dir="ltr"><BarChart data={all.slice(0,8)} layout="vertical" accessibilityLayer margin={{left:12,right:16}}><CartesianGrid horizontal={false} strokeDasharray="3 3"/><XAxis type="number" tickFormatter={v=>n(v)} axisLine={false} tickLine={false}/><YAxis type="category" dataKey="name" width={86} tick={{fontSize:10}} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent formatter={value=>[n(Number(value)),t('reports.kills')]}/>}/><Bar dataKey="kills" fill="var(--primary)" radius={[0,4,4,0]}/></BarChart></ChartContainer></CardContent></Card>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.categoryDistribution')}</CardTitle></CardHeader><CardContent><div className="grid items-center gap-3 sm:grid-cols-2"><ChartContainer config={config} className="mx-auto h-52 w-full aspect-auto" dir="ltr"><PieChart accessibilityLayer><Pie data={categories} nameKey="name" dataKey="kills" innerRadius="58%" outerRadius="88%" paddingAngle={2} stroke="none">{categories.map(c=><Cell key={c.key} fill={c.color}/>)}</Pie><ChartTooltip content={<ChartTooltipContent formatter={(value,name)=>[n(Number(value)),String(name)]}/>}/></PieChart></ChartContainer><div className="flex min-w-0 flex-col gap-3">{categories.map(c=><div key={c.key} className="flex items-center gap-2 text-sm"><span className={'size-2.5 shrink-0 rounded-full '+c.dot}/><span className="flex-1 truncate">{c.name}</span><span className="font-medium tabular-nums">{pct(c.kills/total)}</span></div>)}</div></div></CardContent></Card>
    </div>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.weaponPerformance')}</CardTitle><div className="flex min-w-0 flex-wrap gap-2"><div className="relative min-w-40 flex-1 sm:max-w-sm"><Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"/><Input type="search" className="ps-9" value={query} onChange={e=>setQuery(e.target.value)} placeholder={t('reports.weaponSearch')} aria-label={t('reports.weaponSearch')}/></div><Select value={category} onValueChange={setCategory} dir={i18n.dir()}><SelectTrigger className="min-w-36" aria-label={t('reports.weaponCategory')}><SelectValue/></SelectTrigger><SelectContent><SelectGroup><SelectItem value="all">{t('reports.allCategories')}</SelectItem>{weaponCategories.map(key=><SelectItem key={key} value={key}>{t(`weapons.${key}`)}</SelectItem>)}</SelectGroup></SelectContent></Select></div></CardHeader><CardContent><div className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[880px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} label={t(`reports.${key}`)} className={key==='weapon'?'text-start':'text-center'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='weapon'}))}/>)}</tr></thead><tbody>{rows.map(w=><tr key={w.id} className="border-b last:border-0"><td className="p-2"><Button variant="ghost" className="h-auto min-h-10 justify-start gap-3 px-2 py-1" onClick={()=>choose(w.id)} aria-pressed={selected.id===w.id}><img src={w.image} alt="" className="h-8 w-20 object-contain opacity-85"/><span className="flex flex-col items-start"><span dir="auto">{w.name}</span><span className="text-xs text-muted-foreground">{t(`weapons.${w.category}`)}</span></span></Button></td>{weaponMetrics.map(key=><td key={key} className={'text-center tabular-nums '+(key==='kills'?'font-medium text-primary':'')}>{display(key,w[key])}</td>)}</tr>)}</tbody></table></div>{!rows.length&&<p className="py-8 text-center text-sm text-muted-foreground">{t('reports.noWeaponResults')}</p>}</CardContent></Card>
    <Card className="min-w-0 border ring-0"><CardHeader><div className="flex flex-wrap items-center justify-between gap-3"><CardTitle className="flex items-center gap-2"><Trophy className="size-5 text-primary"/>{t('reports.weaponSpecialists')}</CardTitle><Select value={selected.id} onValueChange={choose} dir={i18n.dir()}><SelectTrigger className="min-w-40" aria-label={t('reports.selectWeapon')}><SelectValue/></SelectTrigger><SelectContent className="max-h-[min(16rem,var(--radix-select-content-available-height))]"><SelectGroup>{all.map(w=><SelectItem key={w.id} value={w.id}>{w.name}</SelectItem>)}</SelectGroup></SelectContent></Select></div></CardHeader><CardContent className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-4 rounded-lg border bg-background/30 p-3"><img src={selected.image} alt="" className="h-14 w-32 object-contain"/><div className="min-w-0 flex-1"><strong dir="auto">{selected.name}</strong><p className="text-xs text-muted-foreground">{t(`weapons.${selected.category}`)}</p></div><div><p className="text-xs text-muted-foreground">{t('reports.topPlayer')}</p><PlayerIdentity name={selected.players[0].name} playerId={selected.players[0].player.id} avatar={selected.players[0].player.avatar}/></div></div>
      <div className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[650px] text-sm"><thead><tr className="border-b text-muted-foreground">{playerColumns.map(key=><SortableColumnHeader key={key} label={t(`reports.${key}`)} className={key==='player'?'text-start':'text-center'} direction={playerSort.key===key?(playerSort.asc?'ascending':'descending'):undefined} onSort={()=>setPlayerSort(old=>({key,asc:old.key===key?!old.asc:key==='player'}))}/>)}</tr></thead><tbody>{specialists.map(p=><tr key={p.player.id} className="border-b last:border-0"><td className="p-2"><PlayerIdentity name={p.name} playerId={p.player.id} avatar={p.player.avatar}/></td>{playerMetrics.map(key=><td key={key} className={'text-center tabular-nums '+(key==='kills'?'font-medium text-primary':'')}>{display(key,p[key])}</td>)}</tr>)}</tbody></table></div>
    </CardContent></Card>
  </div>
}
