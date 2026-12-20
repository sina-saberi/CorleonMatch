import { ScrollableChartContainer } from '@/components/molecules/scrollable-chart-container'
import { useState } from 'react'
import { Map, MapPin, Crosshair, Swords, Trophy, Footprints, Skull } from 'lucide-react'
import { useOutletContext } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { BarChart, Bar, CartesianGrid, XAxis, YAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { compareMetric, type ReportMatch } from './report-data'
import { mapReport, spatialReport } from './report-map-data'

const columns=['player','matches','kills','deaths','kd','winRate','rating'] as const
type Column=typeof columns[number]
const modes=[{key:'movement',icon:Footprints},{key:'killLocations',icon:Crosshair},{key:'deathLocations',icon:Skull}] as const

export function ReportMapsPage(){
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const matches=useOutletContext<ReportMatch[]>()
  const maps=mapReport(matches)
  const [selectedMap,setSelectedMap]=useState('')
  const [mode,setMode]=useState<typeof modes[number]['key']>('movement')
  const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'kills',asc:false})
  const selected=maps.find(m=>m.map===selectedMap)??maps[0]
  const spatial = spatialReport(matches, selected?.map ?? '', mode)
  const maxDensity = spatial.cells.reduce((max, cell) => Math.max(max, cell.count), 1)
  const n=(v:number|null,digits=0)=>v==null?'—':formatNumber(v,language,{minimumFractionDigits:digits,maximumFractionDigits:digits})
  const pct=(v:number|null)=>v==null?'—':formatNumber(v,language,{style:'percent',maximumFractionDigits:1})
  const combat=[...maps].filter(m=>m.kills!=null).sort((a,b)=>compareMetric(a.kills,b.kills,false))[0]
  const chartData=maps.map(m=>({map:m.map,matches:m.matches,ct:m.sides[0].kills,t:m.sides[1].kills}))
  const config={matches:{label:t('reports.matches'),color:'var(--primary)'}} satisfies ChartConfig
  const sideConfig={ct:{label:t('reports.counterTerrorist'),color:'#60a5fa'},t:{label:t('reports.terrorist'),color:'var(--primary)'}} satisfies ChartConfig
  const rows=selected?[...selected.players].sort((a,b)=>{
    const x=sort.key==='player'?a.name:a[sort.key],y=sort.key==='player'?b.name:b[sort.key]
    return compareMetric(x,y,sort.asc)
  }):[]
  if(!selected)return <Card className="border ring-0"><CardContent className="flex flex-col items-center gap-3 py-12 text-muted-foreground"><Map className="size-9"/><p className="text-sm">{t('reports.noMapResults')}</p></CardContent></Card>
  return <div className="flex min-w-0 flex-col gap-4">
    <div className="grid grid-cols-2 gap-3 xl:grid-cols-4">
      {([{key:'mapsPlayed',icon:Map,value:n(maps.length),detail:''},{key:'totalMatches',icon:Swords,value:n(matches.length),detail:''},{key:'mostPlayedMap',icon:MapPin,value:maps[0].map,detail:n(maps[0].matches)+' '+t('reports.matches')},{key:'mostCombat',icon:Crosshair,value:combat?.map??'—',detail:n(combat?.kills??null)+' '+t('reports.kills')}] as const).map(({key,icon:Icon,value,detail})=><Card key={key} className="min-w-0 gap-2 border p-4 ring-0"><div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground sm:text-sm">{t(`reports.${key}`)}</span><Icon className="size-5 shrink-0 text-primary"/></div><strong className="truncate text-2xl tabular-nums">{value}</strong>{detail&&<p className="text-xs text-muted-foreground">{detail}</p>}</Card>)}
    </div>
    <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
      {maps.map(m=><Card key={m.map} className={'min-w-0 overflow-hidden border py-0 ring-0 '+(selected.map===m.map?'border-primary/60':'')}><Button variant="ghost" aria-pressed={selected.map===m.map} onClick={()=>setSelectedMap(m.map)} className="relative isolate flex h-36 w-full items-end justify-start overflow-hidden rounded-none bg-muted p-4 hover:bg-muted"><span className="absolute inset-0 -z-10">{m.image?<img src={m.image} alt="" className="size-full object-cover"/>:<Map className="absolute end-6 top-4 size-24 text-muted-foreground/30"/>}</span><span className="absolute inset-0 -z-10 bg-linear-to-t from-background via-background/40 to-transparent"/><span className="text-xl font-bold text-foreground">{m.map}</span><span className="ms-auto rounded-md border border-white/10 bg-background/80 px-2 py-1 text-xs tabular-nums">{pct(m.share)}</span></Button><CardContent className="grid grid-cols-3 gap-3 pb-4">{([{key:'matches',value:m.matches},{key:'kills',value:m.kills},{key:'mapPlayers',value:m.users}] as const).map(s=><div key={s.key}><p className="text-xs text-muted-foreground">{t(`reports.${s.key}`)}</p><strong className="text-lg tabular-nums">{n(s.value)}</strong></div>)}</CardContent></Card>)}
    </div>
    <div className="grid min-w-0 gap-3 xl:grid-cols-2">
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.mapActivity')}</CardTitle></CardHeader><CardContent><ScrollableChartContainer categoryCount={chartData.length} config={config} className="h-56 w-full aspect-auto" dir="ltr"><BarChart data={chartData} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="map" axisLine={false} tickLine={false}/><YAxis width="auto" allowDecimals={false} tickFormatter={v=>n(v)} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent formatter={v=>[n(Number(v)),t('reports.matches')]}/>}/><Bar dataKey="matches" fill="var(--primary)" radius={[4,4,0,0]} maxBarSize={64}/></BarChart></ScrollableChartContainer></CardContent></Card>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.sideKills')}</CardTitle></CardHeader><CardContent><div className="mb-3 flex flex-wrap gap-4 text-xs"><span className="flex items-center gap-2"><span className="size-2 rounded-full bg-blue-400"/>{t('reports.counterTerrorist')}</span><span className="flex items-center gap-2"><span className="size-2 rounded-full bg-primary"/>{t('reports.terrorist')}</span></div><ScrollableChartContainer categoryCount={chartData.length} seriesCount={2} config={sideConfig} className="h-56 w-full aspect-auto" dir="ltr"><BarChart data={chartData} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="map" axisLine={false} tickLine={false}/><YAxis width="auto" tickFormatter={v=>n(v)} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent formatter={(v,name)=>[n(Number(v)),sideConfig[name as keyof typeof sideConfig]?.label]}/>}/><Bar dataKey="ct" fill="#60a5fa" radius={[4,4,0,0]} maxBarSize={40}/><Bar dataKey="t" fill="var(--primary)" radius={[4,4,0,0]} maxBarSize={40}/></BarChart></ScrollableChartContainer></CardContent></Card>
    </div>
    <Card className="min-w-0 border ring-0"><CardHeader><div className="flex flex-wrap items-center justify-between gap-3"><CardTitle className="flex items-center gap-2"><Trophy className="size-5 text-primary"/>{t('reports.mapSpecialists')}</CardTitle><Select value={selected.map} onValueChange={setSelectedMap} dir={i18n.dir()}><SelectTrigger className="min-w-40" aria-label={t('reports.selectMap')}><SelectValue/></SelectTrigger><SelectContent className="max-h-[min(16rem,var(--radix-select-content-available-height))]"><SelectGroup>{maps.map(m=><SelectItem key={m.map} value={m.map}>{m.map}</SelectItem>)}</SelectGroup></SelectContent></Select></div></CardHeader><CardContent className="flex flex-col gap-4">
      <div className="grid gap-3 rounded-xl border bg-background/30 p-4 sm:grid-cols-2">{selected.sides.map(s=><div key={s.side} className="flex flex-col gap-2"><div className="flex items-center justify-between gap-2"><span className={'text-sm font-medium '+(s.side==='ct'?'text-blue-400':'text-primary')}>{t(s.side==='ct'?'reports.counterTerrorist':'reports.terrorist')}</span><strong className="tabular-nums">{pct(selected.kills==null||s.kills==null||selected.kills===0?null:s.kills/selected.kills)}</strong></div><progress aria-label={t(s.side==='ct'?'reports.counterTerrorist':'reports.terrorist')} value={s.kills??undefined} max={Math.max(1,selected.kills??1)} className={'h-2 w-full appearance-none overflow-hidden rounded-full bg-muted [&::-webkit-progress-bar]:bg-muted '+(s.side==='ct'?'[&::-webkit-progress-value]:bg-blue-400 [&::-moz-progress-bar]:bg-blue-400':'[&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary')}/><p className="text-xs tabular-nums text-muted-foreground">{n(s.kills)} {t('reports.kills')} · {n(s.deaths)} {t('reports.deaths')}</p></div>)}</div>
      <div className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[700px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} label={t(`reports.${key}`)} className={key==='player'?'text-start':'text-center'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='player'}))}/>)}</tr></thead><tbody>{rows.map(p=><tr key={p.player.id} className="border-b last:border-0"><td className="p-2"><PlayerIdentity name={p.name} playerId={p.player.id} avatar={p.player.avatar}/></td><td className="text-center tabular-nums">{n(p.matches)}</td><td className="text-center tabular-nums text-primary">{n(p.kills)}</td><td className="text-center tabular-nums">{n(p.deaths)}</td><td className="text-center tabular-nums">{n(p.kd,2)}</td><td className="text-center tabular-nums">{pct(p.winRate)}</td><td className="text-center tabular-nums">{n(p.rating,2)}</td></tr>)}</tbody></table></div>
    </CardContent></Card>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.heatmap')} · {selected.map}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3"><div className="flex flex-wrap gap-2">{modes.map(({key,icon:Icon})=><Button key={key} variant={mode===key?'default':'outline'} aria-pressed={mode===key} onClick={()=>setMode(key)}><Icon/>{t(`reports.${key}`)}</Button>)}</div>{spatial.covered > 0 && <p className="text-xs text-muted-foreground">{t('reports.heatmapCoverage', { covered: n(spatial.covered), total: n(spatial.total) })}</p>}
      {spatial.bounds && spatial.cells.length > 0 ? <svg role="img" aria-label={`${selected.map} ${t(`reports.${mode}`)}`} viewBox={`${spatial.bounds.x} ${spatial.bounds.y} ${spatial.bounds.width} ${spatial.bounds.height}`} className="h-80 w-full rounded-lg border bg-background">
        {spatial.cells.map(cell => <rect key={`${cell.x}:${cell.y}`} x={cell.x} y={cell.y} width={1} height={1} className="fill-primary" opacity={0.15 + 0.85 * Math.sqrt(cell.count / maxDensity)}><title>{n(cell.count)}</title></rect>)}
      </svg> : <div className="flex min-h-48 flex-col items-center justify-center gap-3 rounded-xl border border-dashed bg-background/30 p-6 text-center text-muted-foreground"><Map className="size-10"/><p className="text-sm">{t(spatial.covered > 0 ? 'reports.heatmapNoEvents' : 'reports.heatmapUnavailable')}</p></div>}</CardContent></Card>
  </div>
}
