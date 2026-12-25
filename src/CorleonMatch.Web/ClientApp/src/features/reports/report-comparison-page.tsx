import { DuelMatrix } from '@/components/organisms/duel-matrix'
import { ScrollableChartContainer } from '@/components/molecules/scrollable-chart-container'
import { useState } from 'react'
import { Plus, X, UsersRound, Check } from 'lucide-react'
import { useOutletContext } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { LineChart, Line, CartesianGrid, XAxis, YAxis, BarChart, Bar } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { ChartContainer, ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { rankPlayers, type ReportMatch } from './report-data'
import { comparisonAccuracy } from './report-comparison-data'

const colors=['var(--primary)','#60a5fa','#34d399','#a78bfa']
const dots=['bg-primary','bg-blue-400','bg-emerald-400','bg-violet-400']
const performanceMetrics = ['adr', 'headshots', 'opening', 'clutchRate', 'accuracy'] as const
const metrics = ['rating', 'rank', 'matches', 'wins', 'winRate', 'kills', 'deaths', 'kd', 'killsPerMatch', 'deathsPerMatch'] as const

export function ReportComparisonPage(){
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const matches=useOutletContext<ReportMatch[]>()
  const ranked=rankPlayers(matches)
  const [chosen,setChosen]=useState<string[]|null>(null)
  const ids=chosen??ranked.slice(0,2).map(p=>p.player.id)
  const selected=ids.flatMap(id=>ranked.filter(p=>p.player.id===id))
  const available=ranked.filter(p=>!ids.includes(p.player.id))
  const n=(v:number|null,digits=0)=>v==null?'—':formatNumber(v,language,{minimumFractionDigits:digits,maximumFractionDigits:digits})
  const pct=(v:number|null)=>v==null?'—':formatNumber(v,language,{style:'percent',maximumFractionDigits:1})
  const rows=selected.map(p=>({...p,killsPerMatch:p.kills==null?null:p.kills/p.matches,
    deathsPerMatch:p.deaths==null?null:p.deaths/p.matches,shooting:comparisonAccuracy(matches,p.player.id)}))
  const config=Object.fromEntries(rows.map((p,i)=>['p'+i,{label:p.name,color:colors[i]}])) satisfies ChartConfig
  const history=matches.map((m,i)=>({match:n(i+1),date:formatDateTime(m.date,language,'shortDate'),...Object.fromEntries(rows.map((p,j)=>['p'+j,m.players.find(e=>e.player.id===p.player.id)?.rating??null]))}))
  const combat=[{metric:t('reports.killsPerMatch'),...Object.fromEntries(rows.map((p,i)=>['p'+i,p.killsPerMatch]))},{metric:t('reports.deathsPerMatch'),...Object.fromEntries(rows.map((p,i)=>['p'+i,p.deathsPerMatch]))}]
  const legend=<div className="flex flex-wrap gap-3">{rows.map((p,i)=><span key={p.player.id} className="flex items-center gap-2 text-xs"><span className={'size-2 rounded-full '+dots[i]}/>{p.name}</span>)}</div>
  const valueText=(key:typeof metrics[number],value:number|null)=>key==='winRate'?pct(value):key==='rating'||key==='kd'||key==='killsPerMatch'||key==='deathsPerMatch'?n(value,2):n(value)
  const performanceText = (key: typeof performanceMetrics[number], row: typeof rows[number]) => {
    if (key === 'accuracy') {
      if (row.shooting.value == null) return t(row.shooting.coveredMaps ? 'reports.noVerifiedShots' : 'profile.statUnavailable')
      return t('profile.recordedMapCount', {
        value: pct(row.shooting.value),
        covered: n(row.shooting.coveredMaps),
        total: n(row.matches),
      })
    }
    if (key === 'clutchRate' && row.clutchAttempts === 0) return t('profile.noClutchAttempts')
    if (key === 'opening' && row.openingKills === 0 && row.openingDeaths === 0) return t('profile.noOpeningDuels')
    return row[key] == null ? t('profile.statUnavailable') : key === 'adr' ? n(row[key], 1) : pct(row[key])
  }
  return <div className="flex min-w-0 flex-col gap-4">
    <Card className="border ring-0"><CardHeader><CardTitle>{t('reports.selectPlayers')}</CardTitle><p className="text-sm text-muted-foreground">{t('reports.selectionHint')}</p></CardHeader><CardContent className="flex flex-col gap-3">
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">{selected.map((p,i)=><div key={p.player.id} className="flex min-w-0 flex-col gap-3 rounded-xl border bg-background/30 p-3"><div className="flex items-center gap-1"><span className={'size-2.5 shrink-0 rounded-full '+dots[i]}/><PlayerIdentity className="flex-1" name={p.name} playerId={p.player.id} avatar={p.player.avatar}/><Button size="icon-sm" variant="ghost" aria-label={t('reports.removePlayer',{name:p.name})} onClick={()=>setChosen(ids.filter(id=>id!==p.player.id))}><X/></Button></div><div className="grid grid-cols-2 gap-3 border-t pt-3"><div><p className="text-xs text-muted-foreground">{t('reports.rating')}</p><strong className="text-xl tabular-nums">{n(p.rating,2)}</strong></div><div><p className="text-xs text-muted-foreground">{t('reports.kd')}</p><strong className="text-xl tabular-nums">{n(p.kd,2)}</strong></div></div></div>)}
      {selected.length<4&&available.length>0&&<div className="flex min-h-28 items-center justify-center rounded-xl border border-dashed p-3"><Select value="" dir={i18n.dir()} onValueChange={id=>setChosen([...selected.map(p=>p.player.id),id])}><SelectTrigger className="w-full border bg-background dark:bg-background" aria-label={t('reports.addPlayer')}><Plus className="size-4 text-primary"/><SelectValue placeholder={t('reports.addPlayer')}/></SelectTrigger><SelectContent><SelectGroup>{available.map(p=><SelectItem key={p.player.id} value={p.player.id}>{p.name}</SelectItem>)}</SelectGroup></SelectContent></Select></div>}</div>
    </CardContent></Card>
    <Card className="min-w-0 border ring-0">
      <CardHeader><CardTitle>{t('statisticsPage.duelMatrix')}</CardTitle></CardHeader>
      <CardContent>
        <DuelMatrix
          rows={ranked.map(p => p.player)}
          columns={ranked.map(p => p.player)}
          pairs={matches.flatMap(m => m.duels ?? [])}
          opponents={matches.flatMap(m => m.players.flatMap(a =>
            m.players.filter(b => a.team !== b.team && a.player.id !== b.player.id)
              .map(b => ({ playerId: a.player.id, opponentId: b.player.id }))))}
          status={!matches.length ? 'Complete' : matches.every(m => m.duels != null) ? 'Complete' : 'IncompleteEvidence'}
          labels={{
            player: t('tournamentStats.player'),
            caption: t('statisticsPage.duelLegend'),
            unavailable: t('statisticsPage.duelUnavailable'),
            empty: t('reports.noResults'),
          }}
        />
      </CardContent>
    </Card>
    {rows.length<2?<Card className="border ring-0"><CardContent className="flex flex-col items-center gap-3 py-12 text-muted-foreground"><UsersRound className="size-9"/><p className="text-sm">{t(ranked.length?'reports.compareMinimum':'reports.noResults')}</p></CardContent></Card>:<>
      <div className="grid min-w-0 gap-3 xl:grid-cols-2">
        <Card className="min-w-0 border ring-0">
          <CardHeader><CardTitle>{t('reports.verifiedPerformance')}</CardTitle></CardHeader>
          <CardContent className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead><tr className="border-b">
                <th scope="col" className="p-2 text-start text-muted-foreground">{t('reports.metric')}</th>
                {rows.map(row => (
                  <th key={row.player.id} scope="col" className="min-w-24 p-2 text-center">
                    <PlayerIdentity className="mx-auto" name={row.name} playerId={row.player.id} avatar={row.player.avatar} />
                  </th>
                ))}
              </tr></thead>
              <tbody>{performanceMetrics.map(key => (
                <tr key={key} className="border-b last:border-0">
                  <th scope="row" className="p-2 text-start font-normal text-muted-foreground">{t(`profile.${key}`)}</th>
                  {rows.map(row => (
                    <td key={row.player.id} className="p-2 text-center tabular-nums">{performanceText(key, row)}</td>
                  ))}
                </tr>
              ))}</tbody>
            </table>
          </CardContent>
        </Card>
        <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.combat')}</CardTitle></CardHeader><CardContent>{legend}<ScrollableChartContainer categoryCount={combat.length} seriesCount={rows.length} config={config} className="h-72 w-full aspect-auto" dir="ltr"><BarChart data={combat} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="metric" tick={{fontSize:11}} axisLine={false} tickLine={false}/><YAxis width="auto" tickFormatter={v=>n(v)} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent formatter={(v,name)=>[n(Number(v),2),config[String(name)]?.label]}/>}/>{rows.map((p,i)=><Bar key={p.player.id} dataKey={'p'+i} fill={colors[i]} radius={[4,4,0,0]}/>)}</BarChart></ScrollableChartContainer></CardContent></Card>
      </div>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.metricComparison')}</CardTitle></CardHeader><CardContent><div className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[560px] text-sm"><thead><tr className="border-b"><th scope="col" className="p-3 text-start text-muted-foreground">{t('reports.metric')}</th>{rows.map((p,i)=><th key={p.player.id} scope="col" className="min-w-28 p-2 text-center"><PlayerIdentity className="mx-auto" name={p.name} playerId={p.player.id} avatar={p.player.avatar}/><div className={'mx-auto mt-2 h-0.5 w-12 rounded '+dots[i]}/></th>)}</tr></thead><tbody>{metrics.map(key=>{const low=key==='rank'||key==='deaths'||key==='deathsPerMatch';const best=Math[low?'min':'max'](...rows.flatMap(p=>p[key]==null?[]:[p[key]!]));const tied=rows.every(p=>p[key]===best);return <tr key={key} className="border-b last:border-0"><th scope="row" className="p-3 text-start font-normal text-muted-foreground">{t(`reports.${key}`)}</th>{rows.map(p=><td key={p.player.id} className="p-2 text-center tabular-nums"><span className={!tied&&p[key]===best?'inline-flex items-center gap-1 rounded-md bg-emerald-500/10 px-2 py-1 font-medium text-emerald-400':'inline-block px-2 py-1'}>{valueText(key,p[key])}{!tied&&p[key]===best&&<Check className="size-3" aria-label={t('reports.bestValue')}/>}</span></td>)}</tr>})}</tbody></table></div></CardContent></Card>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.ratingProgression')}</CardTitle></CardHeader><CardContent>{legend}<ChartContainer config={config} className="h-64 w-full aspect-auto" dir="ltr"><LineChart data={history} accessibilityLayer margin={{left:0,right:12}}><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="match" axisLine={false} tickLine={false}/><YAxis width="auto" domain={['auto','auto']} tickFormatter={v=>n(v,2)} axisLine={false} tickLine={false}/><ChartTooltip content={<ChartTooltipContent labelFormatter={(_,payload)=>payload[0]?.payload.date} formatter={(v,name)=>[n(Number(v),2),config[String(name)]?.label]}/>}/>{rows.map((p,i)=><Line key={p.player.id} dataKey={'p'+i} stroke={colors[i]} strokeWidth={2} dot={{r:3}} connectNulls={false}/>)}</LineChart></ChartContainer></CardContent></Card>
    </>}
  </div>
}
