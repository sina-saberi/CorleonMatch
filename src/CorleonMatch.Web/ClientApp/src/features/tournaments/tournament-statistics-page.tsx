import { useState } from 'react'
import { Trophy, Crosshair, Target, Shield, Flame, Bomb, ArrowDownUp, ChartNoAxesColumn } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { LineChart, Line, XAxis, YAxis, CartesianGrid } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { previewPlayerId } from '@/features/players/player-preview-data'
import { ChartContainer, ChartTooltip, ChartTooltipContent } from '@/components/ui/chart'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { weaponCatalog, mapCatalog } from './tournament-catalog'
import { useTournamentDetails } from './tournament-details-context'

const samples = [
  { name: 'sina corleon', kills: [19,28,17], deaths: [12,10,10], hs: 62, adr: 112, rating: 1.84 },
  { name: 'NightWolf', kills: [25,18,24], deaths: [12,14,12], hs: 41, adr: 105, rating: 1.72 },
  { name: '7Reza', kills: [14,16,18], deaths: [13,13,11], hs: 46, adr: 89, rating: 1.29 },
  { name: 'DarK', kills: [15,14,14], deaths: [13,13,13], hs: 38, adr: 81, rating: 1.12 },
  { name: 'V1per', kills: [12,11,12], deaths: [14,14,14], hs: 29, adr: 76, rating: .91 },
]
const columns = ['kills','deaths','kd','hs','adr','rating'] as const
type Column = typeof columns[number]
type Metric = 'kills' | 'kd' | 'adr'
const sum = (values: number[]) => values.reduce((a,b) => a+b,0)

export function TournamentStatisticsPage() {
  const { t, i18n } = useTranslation()
  const { tournament, config } = useTournamentDetails()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const n = (value: number, digits = 0) => formatNumber(value, language, { maximumFractionDigits: digits, minimumFractionDigits: digits })
  const [sort, setSort] = useState<Column>('rating')
  const [ascending, setAscending] = useState(false)
  const [metric, setMetric] = useState<Metric>('kills')
  const count = tournament.matchEvidenceAvailable === false ? 0 : Math.min(tournament.completedMatches, 3)
  if (!count) return <Card className="items-center gap-3 border p-8 text-center ring-0"><ChartNoAxesColumn className="size-9 text-primary" /><CardTitle>{t('tournamentDetails.statistics')}</CardTitle><p className="text-sm text-muted-foreground">{t('tournamentStats.empty')}</p></Card>
  const rows = samples.map(p => { const kills = sum(p.kills.slice(0,count)); const deaths = sum(p.deaths.slice(0,count)); return {...p, kills, deaths, kd: kills / Math.max(1,deaths)} })
  const sorted = [...rows].sort((a,b) => (a[sort]-b[sort])*(ascending ? 1 : -1))
  const top = [...rows].sort((a,b)=>b.kills-a.kills)[0]
  const highlights = [
    { icon: Trophy, label: 'mvp', name: rows[0].name, value: n(rows[0].rating,2) },
    { icon: Crosshair, label: 'mostKills', name: top.name, value: n(top.kills) },
    { icon: Target, label: 'accuracy', name: rows[0].name, value: n(42.8,1)+'%' },
    { icon: Shield, label: 'clutch', name: 'DarK', value: n(1)+' vs '+n(4) },
    { icon: Flame, label: 'streak', name: '7Reza', value: n(9) },
    { icon: Bomb, label: 'utility', name: 'V1per', value: n(824) },
  ] as const
  const chart = config.maps.slice(0,count).map((id,i)=>({ map: mapCatalog.find(m=>m.id===id)?.name ?? id, ...Object.fromEntries(samples.slice(0,3).map((p,j)=>['p'+j, metric==='kills'?p.kills[i]:metric==='kd'?Number((p.kills[i]/p.deaths[i]).toFixed(2)):p.adr+[ -8, 12,-4][i]])) }))
  const chartConfig = { p0:{label:samples[0].name,color:'var(--primary)'},p1:{label:samples[1].name,color:'#60A5FA'},p2:{label:samples[2].name,color:'var(--muted-foreground)'} }
  const comparisons = [{label:'rounds',a:9,b:7},{label:'kills',a:79,b:73},{label:'tSide',a:4,b:3},{label:'ctSide',a:5,b:4},{label:'pistolRounds',a:1,b:1},{label:'clutches',a:3,b:2},{label:'utilityDamage',a:613,b:507},{label:'plants',a:4,b:3}] as const
  const weapons = [{id:'ak47',kills:49,hs:58},{id:'m4a1',kills:37,hs:46},{id:'awp',kills:29,hs:21},{id:'deagle',kills:21,hs:71},{id:'usp',kills:15,hs:53}]
  return <div className="flex min-w-0 flex-col gap-3">
    <div className="grid grid-cols-2 gap-3 md:grid-cols-3 2xl:grid-cols-6">{highlights.map(({icon:Icon,label,name,value})=><Card key={label} size="sm" className="min-w-0 gap-2 border p-3 ring-0"><div className="flex items-center gap-2 text-xs text-muted-foreground"><Icon className="size-4 shrink-0 text-primary" />{t(`tournamentStats.${label}`)}</div><PlayerIdentity name={name} playerId={previewPlayerId(name)} /><strong className="text-lg text-primary tabular-nums">{value}</strong></Card>)}</div>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('tournamentStats.leaderboard')}</CardTitle></CardHeader><CardContent className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[540px] text-sm"><thead><tr className="border-b text-muted-foreground"><th scope="col" className="p-2 text-start">{t('tournamentStats.player')}</th>{columns.map(key=><th scope="col" key={key} aria-sort={sort===key?(ascending?'ascending':'descending'):'none'}><Button variant="ghost" size="sm" onClick={()=>{setAscending(sort===key?!ascending:false);setSort(key)}} className="gap-1 px-2 text-xs">{t(`tournamentStats.${key}`)}<ArrowDownUp className="size-3" /></Button></th>)}</tr></thead><tbody>{sorted.map((p,i)=><tr key={p.name} className="border-b last:border-0"><td className="whitespace-nowrap p-3"><div className="flex items-center gap-2"><span className="w-5 shrink-0 text-center tabular-nums text-primary">{n(i+1)}</span><PlayerIdentity name={p.name} playerId={previewPlayerId(p.name)} /></div></td>{columns.map(key=><td key={key} className="p-2 text-center tabular-nums">{n(p[key],key==='kd'||key==='rating'?2:0)}{key==='hs'?'%':''}</td>)}</tr>)}</tbody></table></CardContent></Card>
    <div className="grid min-w-0 items-start gap-3 xl:grid-cols-2">
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('tournamentStats.comparison')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3"><div className="flex justify-between text-sm font-semibold"><span className="text-sky-400">{t('tournamentDetails.team')} Alpha</span><span className="text-primary">{t('tournamentDetails.team')} Bravo</span></div>{comparisons.map(({label,a,b})=><div key={label} className="flex flex-col gap-1"><div className="flex justify-between gap-2 text-xs"><span className="text-sky-400 tabular-nums">{n(a*count)}</span><span className="text-muted-foreground">{t(`tournamentStats.${label}`)}</span><span className="text-primary tabular-nums">{n(b*count)}</span></div><div className="flex h-2 overflow-hidden rounded-full bg-muted" role="img" aria-label={n(a*count)+' / '+n(b*count)}><svg className="size-full" viewBox="0 0 100 8" preserveAspectRatio="none"><rect width={100*a/(a+b)} height="8" fill="#60A5FA"/><rect x={100*a/(a+b)} width={100*b/(a+b)} height="8" fill="var(--primary)"/></svg></div></div>)}</CardContent></Card>
      <div className="flex min-w-0 flex-col gap-3">
        <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('tournamentStats.progression')}</CardTitle><div className="flex flex-wrap gap-1">{(['kills','kd','adr'] as const).map(key=><Button key={key} size="sm" variant={metric===key?'default':'outline'} aria-pressed={metric===key} onClick={()=>setMetric(key)}>{t(`tournamentStats.${key}`)}</Button>)}</div></CardHeader><CardContent><ChartContainer config={chartConfig} className="h-56 w-full aspect-auto" dir="ltr"><LineChart accessibilityLayer data={chart}><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="map" tickLine={false} axisLine={false}/><YAxis width={35} tickLine={false} axisLine={false} tickFormatter={v=>n(v,metric==='kd'?1:0)}/><ChartTooltip content={<ChartTooltipContent/>}/>{['p0','p1','p2'].map(key=><Line key={key} dataKey={key} stroke={'var(--color-'+key+')'} strokeWidth={2} dot={{r:3}}/>)}</LineChart></ChartContainer><div className="flex flex-wrap gap-3 text-xs text-muted-foreground">{Object.entries(chartConfig).map(([key,p])=><span key={key}>{p.label}</span>)}</div></CardContent></Card>
        <Card className="border ring-0"><CardHeader><CardTitle>{t('tournamentStats.weaponEfficiency')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3">{weapons.map(w=>{const weapon=weaponCatalog.find(p=>p.id===w.id);return <div key={w.id} className="flex items-center gap-3"><img src={weapon?.image} alt="" className="h-8 w-16 shrink-0 object-contain brightness-0 invert"/><div className="flex min-w-0 flex-1 flex-col gap-1"><div className="flex flex-wrap justify-between gap-1 text-xs"><span>{weapon?.name}</span><span className="text-muted-foreground">{n(w.kills*count)} {t('tournamentStats.kills')} · {n(w.hs)}% HS</span></div><svg className="h-1.5 w-full overflow-hidden rounded-full" viewBox="0 0 100 6" preserveAspectRatio="none"><rect width="100" height="6" fill="var(--muted)"/><rect width={100*w.kills/49} height="6" fill="var(--primary)"/></svg></div></div>})}</CardContent></Card>
      </div>
    </div>
  </div>
}
