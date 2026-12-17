import { useState } from 'react'
import { Trophy, Crosshair, Target, Shield, Flame, Bomb, ArrowDownUp, ChartNoAxesColumn } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { LineChart, Line, XAxis, YAxis, CartesianGrid } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { ChartContainer, ChartTooltip, ChartTooltipContent } from '@/components/ui/chart'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { weaponCatalog, mapCatalog } from './tournament-catalog'
import { useTournamentDetails } from './tournament-details-context'
import { tournamentPlayerRows, tournamentTeamComparisons, playerMapMetrics } from './tournament-result-data'

const columns = ['kills','deaths','kd','hs','adr','rating'] as const
type Column = typeof columns[number]
type Metric = 'kills' | 'kd' | 'adr'

export function TournamentStatisticsPage() {
  const { t, i18n } = useTranslation()
  const { detail, results, resultsPending, resultsError } = useTournamentDetails()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const n = (value: number | null | undefined, digits = 0) => value == null ? '—' : formatNumber(value, language, { maximumFractionDigits: digits, minimumFractionDigits: digits })
  const [sort, setSort] = useState<Column>('rating')
  const [ascending, setAscending] = useState(false)
  const [metric, setMetric] = useState<Metric>('kills')
  const [chartTeam, setChartTeam] = useState<'Alpha' | 'Bravo'>('Alpha')
  const maps = results?.maps ?? []
  const count = maps.filter(map => map.completed).length
  if (!count) return <Card className="items-center gap-3 border p-8 text-center ring-0"><ChartNoAxesColumn className="size-9 text-primary" /><CardTitle>{t('tournamentDetails.statistics')}</CardTitle><p className="text-sm text-muted-foreground">{t(resultsError ? 'common.connectionError' : resultsPending ? 'common.loading' : 'tournamentStats.empty')}</p></Card>
  const rows = tournamentPlayerRows(maps, detail.roster)
  const sorted = [...rows].sort((a,b) => a[sort] == null ? b[sort] == null ? 0 : 1 : b[sort] == null ? -1 : (a[sort]! - b[sort]!) * (ascending ? 1 : -1))
  const top = [...rows].filter(row => row.kills != null).sort((a,b) => b.kills! - a.kills!)[0]
  const accurate = [...rows].filter(row => row.accuracy != null).sort((a,b) => b.accuracy! - a.accuracy!)[0]
  // TODO(BACKEND_REPORT): MVP/rating, clutch, streak and utility highlights have no persisted evidence.
  const highlights = [
    { icon: Trophy, label: 'mvp', name: '—', value: '—' },
    { icon: Crosshair, label: 'mostKills', name: top?.name ?? '—', value: n(top?.kills) },
    { icon: Target, label: 'accuracy', name: accurate?.name ?? '—', value: accurate?.accuracy == null ? '—' : formatNumber(accurate.accuracy, language, { style: 'percent', maximumFractionDigits: 1 }) },
    { icon: Shield, label: 'clutch', name: '—', value: '—' },
    { icon: Flame, label: 'streak', name: '—', value: '—' },
    { icon: Bomb, label: 'utility', name: '—', value: '—' },
  ] as const
  const leaders = rows.filter(player => player.team === chartTeam)
  const chart = maps.filter(map => map.completed).map(map => ({ map: mapCatalog.find(item => item.id === map.name)?.name ?? map.name,
    ...Object.fromEntries(leaders.map((player,index) => ['p'+index, playerMapMetrics(map.players.find(row => row.userId === player.id))[metric]])) }))
  const chartConfig = Object.fromEntries(leaders.map((player,index) => ['p'+index, { label: player.name, color: `hsl(${(index * 137.508 + 25) % 360} 75% 58%)` }]))
  const comparisons = tournamentTeamComparisons(maps)
  // TODO(BACKEND_REPORT): weapon-level kills/headshot coverage is not persisted; retain the approved slots with unknown values.
  const weapons = ['ak47','m4a1','awp','deagle','usp'].map(id => ({ id, kills: null, hs: null }))
  return <div className="flex min-w-0 flex-col gap-3">
    <div className="grid grid-cols-2 gap-3 md:grid-cols-3 2xl:grid-cols-6">{highlights.map(({icon:Icon,label,name,value})=><Card key={label} size="sm" className="min-w-0 gap-2 border p-3 ring-0"><div className="flex items-center gap-2 text-xs text-muted-foreground"><Icon className="size-4 shrink-0 text-primary" />{t(`tournamentStats.${label}`)}</div><PlayerIdentity name={name}  /><strong className="text-lg text-primary tabular-nums">{value}</strong></Card>)}</div>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('tournamentStats.leaderboard')}</CardTitle></CardHeader><CardContent className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[540px] text-sm"><thead><tr className="border-b text-muted-foreground"><th scope="col" className="p-2 text-start">{t('tournamentStats.player')}</th>{columns.map(key=><th scope="col" key={key} aria-sort={sort===key?(ascending?'ascending':'descending'):'none'}><Button variant="ghost" size="sm" onClick={()=>{setAscending(sort===key?!ascending:false);setSort(key)}} className="gap-1 px-2 text-xs">{t(`tournamentStats.${key}`)}<ArrowDownUp className="size-3" /></Button></th>)}</tr></thead><tbody>{sorted.map((p,i)=><tr key={p.id} className="border-b last:border-0"><td className="whitespace-nowrap p-3" title={p.coverage}><div className="flex items-center gap-2"><span className="w-5 shrink-0 text-center tabular-nums text-primary">{n(i+1)}</span><PlayerIdentity name={p.name}  /></div></td>{columns.map(key=><td key={key} className="p-2 text-center tabular-nums">{key === 'hs' ? p.hs == null ? '—' : formatNumber(p.hs, language, { style: 'percent', maximumFractionDigits: 0 }) : n(p[key],key==='kd'||key==='rating'?2:0)}</td>)}</tr>)}</tbody></table></CardContent></Card>
    <div className="grid min-w-0 items-start gap-3 xl:grid-cols-2">
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('tournamentStats.comparison')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3"><div className="flex justify-between text-sm font-semibold"><span className="text-sky-400">{t('tournamentDetails.team')} Alpha</span><span className="text-primary">{t('tournamentDetails.team')} Bravo</span></div>{comparisons.map(({label,a,b})=><div key={label} className="flex flex-col gap-1"><div className="flex justify-between gap-2 text-xs"><span className="text-sky-400 tabular-nums">{n(a)}</span><span className="text-muted-foreground">{t(`tournamentStats.${label}`)}</span><span className="text-primary tabular-nums">{n(b)}</span></div><div className="flex h-2 overflow-hidden rounded-full bg-muted" role="img" aria-label={n(a)+' / '+n(b)}><svg className="size-full" viewBox="0 0 100 8" preserveAspectRatio="none"><rect width={a != null && b != null && a+b > 0 ? 100*a/(a+b) : 0} height="8" fill="#60A5FA"/><rect x={a != null && b != null && a+b > 0 ? 100*a/(a+b) : 0} width={a != null && b != null && a+b > 0 ? 100*b/(a+b) : 0} height="8" fill="var(--primary)"/></svg></div></div>)}</CardContent></Card>
      <div className="flex min-w-0 flex-col gap-3">
        <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('tournamentStats.progression')}</CardTitle><fieldset className="flex flex-wrap gap-3 text-sm" aria-label={t('tournamentDetails.team')}>{(['Alpha','Bravo'] as const).map(team => <label key={team} className="flex cursor-pointer items-center gap-2"><input type="radio" name="performance-team" className="size-4 accent-primary" checked={chartTeam === team} onChange={() => setChartTeam(team)} />{t(team === 'Alpha' ? 'operations.alpha' : 'operations.bravo')}</label>)}</fieldset><div className="flex flex-wrap gap-1">{(['kills','kd','adr'] as const).map(key=><Button key={key} size="sm" variant={metric===key?'default':'outline'} aria-pressed={metric===key} onClick={()=>setMetric(key)}>{t(`tournamentStats.${key}`)}</Button>)}</div></CardHeader><CardContent><ChartContainer config={chartConfig} className="h-56 w-full aspect-auto" dir="ltr"><LineChart accessibilityLayer data={chart}><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="map" tickLine={false} axisLine={false}/><YAxis width={35} tickLine={false} axisLine={false} tickFormatter={v=>n(v,metric==='kd'?1:0)}/><ChartTooltip content={<ChartTooltipContent/>}/>{Object.keys(chartConfig).map(key=><Line key={key} dataKey={key} stroke={'var(--color-'+key+')'} strokeWidth={2} dot={{r:3}}/>)}</LineChart></ChartContainer><div className="flex flex-wrap gap-3 text-xs text-muted-foreground">{Object.entries(chartConfig).map(([key,p])=><span key={key} className="flex items-center gap-1.5"><span className="size-2 rounded-full" style={{ backgroundColor: p.color }} />{p.label}</span>)}</div></CardContent></Card>
        <Card className="border ring-0"><CardHeader><CardTitle>{t('tournamentStats.weaponEfficiency')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3">{weapons.map(w=>{const weapon=weaponCatalog.find(p=>p.id===w.id);return <div key={w.id} className="flex items-center gap-3"><img src={weapon?.image} alt="" className="h-8 w-16 shrink-0 object-contain brightness-0 invert"/><div className="flex min-w-0 flex-1 flex-col gap-1"><div className="flex flex-wrap justify-between gap-1 text-xs"><span>{weapon?.name}</span><span className="text-muted-foreground">{n(w.kills)} {t('tournamentStats.kills')} · {n(w.hs)} HS</span></div><svg className="h-1.5 w-full overflow-hidden rounded-full" viewBox="0 0 100 6" preserveAspectRatio="none"><rect width="100" height="6" fill="var(--muted)"/><rect width={0} height="6" fill="var(--primary)"/></svg></div></div>})}</CardContent></Card>
      </div>
    </div>
  </div>
}
