import { columnPinClassName } from '@/lib/table-column-pinning'
import { ContentState } from '@/components/organisms/content-state'
import { OfflineRadarIllustration } from '@/components/atoms/offline-radar-illustration'
import { DuelMatrix } from '@/components/organisms/duel-matrix'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Trophy, Crosshair, Target, Shield, Flame, Bomb, ArrowDownUp } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { LineChart, Line, XAxis, YAxis, CartesianGrid } from 'recharts'
import type { StatisticMetric, TournamentResults } from '@/api/generated/models'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { TooltipProvider } from '@/components/ui/tooltip'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { ChartContainer, ChartTooltip } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { weaponCatalog, mapCatalog } from '@/constants/game-catalog'
import { statisticText, sortedStatisticsPlayers } from '@/lib/statistics-presentation'
import { MatchBodyHeatmap } from '@/components/organisms/match-body-heatmap'
import { MatchTacticalReports } from '@/components/organisms/match-tactical-reports'

const teamColumns = ['kills','deaths','kd','hs','adr','rating'] as const
type Column = typeof teamColumns[number] | 'accuracy' | 'headshots'
const comparisons = ['rounds','kills','tSide','ctSide','pistolRounds','clutches','utilityDamage','plants'] as const
const legendColors = ['bg-chart-1','bg-chart-2','bg-chart-3','bg-chart-4','bg-chart-5']
const highlights = [
  { icon:Trophy, key:'mvp' },{ icon:Crosshair,key:'mostKills' },{ icon:Target,key:'accuracy' },
  { icon:Shield,key:'clutch' },{ icon:Flame,key:'streak' },{ icon:Bomb,key:'utility' },
] as const

export function MatchStatisticsSkeleton({ deathmatch = false }: { deathmatch?: boolean }) {
  const columns = deathmatch ? teamColumns.filter(c => c !== 'rating' && c !== 'adr') : teamColumns
  const { t } = useTranslation()
  return <div role="status" aria-busy="true" aria-label={t('common.loading')} className="flex min-w-0 flex-col gap-3">
    <div aria-hidden="true" className="grid grid-cols-2 gap-3 md:grid-cols-3 2xl:grid-cols-6 motion-safe:animate-pulse">
      {highlights.filter(h => !deathmatch || h.key === 'mostKills' || h.key === 'accuracy' || h.key === 'streak').map(({ key, icon: Icon }) => <Card key={key} size="sm" className="min-w-0 gap-2 border p-3 ring-0"><div className="flex items-center gap-2 text-xs text-muted-foreground"><Icon className="size-4 text-primary" />{key === 'utility' ? t('statisticsPage.utilityTitle') : t(`tournamentStats.${key}`)}</div><div className="h-5 w-2/3 rounded bg-muted" /><div className="h-5 w-1/3 rounded bg-muted" /></Card>)}
    </div>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('tournamentStats.leaderboard')}</CardTitle></CardHeader><CardContent><div className="overflow-x-auto [scrollbar-width:thin]">
      <table className="w-full min-w-[540px] text-sm"><thead><tr className="border-b text-muted-foreground"><th scope="col" className={columnPinClassName('start', 'p-2 text-start', true)}>{t('tournamentStats.player')}</th>{columns.map(key => <th scope="col" key={key} className={columnPinClassName(key === 'rating' ? 'end' : undefined, 'p-2 text-xs', true)}>{t(`tournamentStats.${key}`)}</th>)}</tr></thead><tbody aria-hidden="true" className="motion-safe:animate-pulse">{Array.from({ length: 10 }, (_, i) => <tr key={i} className="border-b last:border-0"><td className={columnPinClassName('start', 'p-3')}><div className="flex items-center gap-2"><div className="size-5 rounded bg-muted" /><div className="size-8 rounded-full bg-muted" /><div className="h-4 w-24 rounded bg-muted" /></div></td>{columns.map(key => <td key={key} className={columnPinClassName(key === 'rating' ? 'end' : undefined, 'p-2')}><div className="mx-auto h-3 w-8 rounded bg-muted" /></td>)}</tr>)}</tbody></table></div>
    </CardContent></Card>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('statisticsPage.duelMatrix')}</CardTitle></CardHeader><CardContent><div aria-hidden="true" className="grid grid-cols-6 gap-1 motion-safe:animate-pulse">{Array.from({ length: 36 }, (_, i) => <div key={i} className="h-10 rounded bg-muted" />)}</div></CardContent></Card>
    {!deathmatch && <div className="grid min-w-0 gap-3 xl:grid-cols-2">
      <Card className="border ring-0"><CardHeader><CardTitle>{t('tournamentStats.comparison')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3 motion-safe:animate-pulse">{comparisons.map(key => <div key={key} className="flex flex-col gap-1"><div className="mx-auto h-4 w-24 rounded bg-muted" /><div className="h-2 rounded-full bg-muted" /></div>)}</CardContent></Card>
      <div className="flex flex-col gap-3"><Card className="border ring-0"><CardHeader><CardTitle>{t('tournamentStats.progression')}</CardTitle></CardHeader><CardContent><div className="flex h-56 flex-col justify-evenly motion-safe:animate-pulse">{Array.from({ length: 5 }, (_, i) => <div key={i} className="border-b border-dashed" />)}</div></CardContent></Card><Card className="border ring-0"><CardHeader><CardTitle>{t('statisticsPage.weaponPerformance')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3 motion-safe:animate-pulse">{Array.from({ length: 5 }, (_, i) => <div key={i} className="flex items-center gap-3"><div className="h-8 w-16 rounded bg-muted" /><div className="flex flex-1 flex-col gap-1"><div className="h-3 w-1/2 rounded bg-muted" /><div className="h-1.5 rounded bg-muted" /></div></div>)}</CardContent></Card></div>
    </div>}
  </div>
}

interface Props {
  results?: TournamentResults
  resultsPending: boolean
  resultsError: boolean
  phase?: string | null
  deathmatch?: boolean
}

export function MatchStatistics({ results, resultsPending, resultsError, phase, deathmatch = false }: Props) {
  const columns: readonly Column[] = deathmatch ? ['kills', 'deaths', 'kd', 'headshots', 'hs', 'accuracy'] : teamColumns
  const visibleHighlights = deathmatch ? highlights.filter(h => h.key === 'mostKills' || h.key === 'accuracy' || h.key === 'streak') : highlights
  const { t,i18n } = useTranslation()
  const report=results?.statistics
  const language=resolveLanguage(i18n.resolvedLanguage)
  const [sort,setSort]=useState<Column>(deathmatch ? 'kills' : 'rating')
  const [ascending,setAscending]=useState(false)
  const [metric,setMetric]=useState<'kills'|'kd'|'adr'>('kills')
  const [chartTeam,setChartTeam]=useState<'Alpha'|'Bravo'>('Alpha')
  const number=(value:number|string, digits=0, percent=false)=>formatNumber(Number(value),language,
    percent?{style:'percent',maximumFractionDigits:1}:{minimumFractionDigits:digits,maximumFractionDigits:digits})
  const display=(value:StatisticMetric|undefined,digits=0,percent=false)=>statisticText(value,language,status=>t(`statisticsPage.states.${status}`),digits,percent)
  const titleHelp=(label:string,explanation:string)=><StatisticExplanation label={t('statisticsPage.helpLabel',{statistic:label})} explanation={explanation}/>
  const sorted=sortedStatisticsPlayers(report?.players??[],sort,ascending)
  const leaders=(report?.players??[]).filter(p=>p.team===chartTeam)
  const chartConfig=Object.fromEntries(leaders.map((p,index)=>['p'+index,{label:p.name,color:`var(--chart-${index%5+1})`}]))
  const chart=(report?.maps??[]).map(map=>({map:mapCatalog.find(m=>m.id===map.name)?.name??map.name,
    ...Object.fromEntries(leaders.map((p,index)=>{const v=map.players.find(row=>row.userId===p.userId)?.metrics[metric];return ['p'+index,v?.status==='Complete'&&v.value!=null?Number(v.value):null]}))}))
  if(resultsPending)return <MatchStatisticsSkeleton deathmatch={deathmatch} />
  if(resultsError)return <ContentState mode="error" message={t('common.connectionError')} />
  const hasAnalysis = results?.maps.some(map => map.analysisStatus === 'Succeeded' || map.players.some(player => player.kills != null))
  if (!report || !hasAnalysis) {
    const processing = results?.maps.some(map => map.analysisStatus === 'Pending' || map.analysisStatus === 'Processing')
    const played = results?.maps.some(map => map.completed || Number(map.alphaScore ?? 0) + Number(map.bravoScore ?? 0) > 0) || phase === 'Completed'
    const inProgress = phase === 'Live' || phase === 'Paused' || phase === 'Resetting'
    const state = resultsPending ? 'common.loading' : processing ? 'tournamentReportState.processing'
      : results?.maps.some(map => map.analysisStatus === 'Failed') ? 'tournamentReportState.failed'
      : inProgress ? 'tournamentReportState.inProgress' : phase === 'Interrupted' ? 'tournamentReportState.interrupted'
      : !played ? 'tournamentReportState.unplayed' : results && !results.analysisEnabled ? 'tournamentReportState.disabled' : 'tournamentReportState.missing'
    return <ContentState mode={resultsPending || processing ? 'loading' : state === 'tournamentReportState.failed' || state === 'tournamentReportState.interrupted' ? 'error' : 'empty'} message={t(state)} illustration={state === 'tournamentReportState.interrupted' ? <OfflineRadarIllustration /> : undefined} />
  }
  const weaponReport = <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-1">{t('statisticsPage.weaponPerformance')}{titleHelp(t('statisticsPage.weaponPerformance'),t('statisticsPage.help.weaponPerformance'))}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3">
          {report.weapons.map(w=>{const weapon=weaponCatalog.find(p=>p.id===w.weapon);return <div key={w.weapon} className="flex items-center gap-3">{weapon?<img src={weapon.image} alt="" className="h-8 w-16 shrink-0 object-contain brightness-0 invert"/>:<Crosshair className="h-8 w-16 shrink-0 text-muted-foreground"/>}<div className="flex min-w-0 flex-1 flex-col gap-1"><div className="flex flex-wrap justify-between gap-1 text-xs"><span>{weapon?.name??w.weapon}</span><span className="text-muted-foreground">{display(w.kills)} {t('tournamentStats.kills')} · {display(w.headshots)} {t('statisticsPage.headshotCount')} ({display(w.headshotPercentage,0,true)})</span></div><div className="h-1.5 w-full overflow-hidden rounded-full bg-muted" role="img" aria-label={display(w.share,0,true)}>{w.share.status==='Complete'&&w.share.value!=null&&<svg className="size-full" viewBox="0 0 100 6" preserveAspectRatio="none"><rect width={Number(w.share.value)*100} height="6" fill="var(--primary)"/></svg>}</div></div></div>})}
          {!report.weapons.length&&<p role="status" className="text-sm text-muted-foreground">{display(report.weaponCoverage)}</p>}
        </CardContent></Card>
  return <TooltipProvider><div className="flex min-w-0 flex-col gap-3">
    <div className="grid grid-cols-2 gap-3 md:grid-cols-3 2xl:grid-cols-6">{visibleHighlights.map(({icon:Icon,key})=>{
      const award=report.awards.find(a=>a.key===key)
      const label=key==='utility'?t('statisticsPage.utilityTitle'):t(`tournamentStats.${key}`)
      return <Card key={key} size="sm" className="min-w-0 gap-2 border p-3 ring-0">
        <div className="flex items-center gap-1 text-xs text-muted-foreground"><Icon className="me-1 size-4 shrink-0 text-primary"/><span>{label}</span>{titleHelp(label,t(`statisticsPage.help.${deathmatch && key === 'mostKills' ? 'deathmatchMostKills' : deathmatch && key === 'streak' ? 'deathmatchStreak' : key}`))}</div>
        {award?.winners.length?<p className="break-words text-sm font-medium" dir="auto">{award.winners.map((w,index)=><span key={w.userId}>{index>0&&' / '}<Link to={'/players/'+encodeURIComponent(w.userId)} className="hover:text-primary hover:underline focus-visible:outline-2 focus-visible:outline-primary">{w.name}</Link></span>)}</p>:award?.metric.status==='NoWinner'?<p className="text-xs text-muted-foreground">{t('statisticsPage.noEligiblePlayer')}</p>:null}
        <strong className="text-sm font-bold text-primary tabular-nums">{key==='clutch'&&award?.metric.status==='Complete'&&award.metric.value!=null?t('statisticsPage.clutchSize',{countText:number(award.metric.value)}):display(award?.metric,key==='mvp'?2:0,key==='accuracy')}</strong>
      </Card>
    })}</div>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle className="flex items-center gap-1">{t('tournamentStats.leaderboard')}{titleHelp(t('tournamentStats.leaderboard'),t(deathmatch ? 'statisticsPage.help.deathmatchLeaderboard' : 'statisticsPage.help.leaderboard'))}</CardTitle></CardHeader><CardContent><div className="overflow-x-auto [scrollbar-width:thin]">
      <table className="w-full min-w-[540px] text-sm"><thead><tr className="border-b text-muted-foreground"><th scope="col" className={columnPinClassName('start', 'p-2 text-start', true)}>{t('tournamentStats.player')}</th>{columns.map(key=><th scope="col" key={key} className={columnPinClassName(key === 'rating' ? 'end' : undefined, key === 'rating' ? 'max-md:min-w-20' : undefined, true)} aria-sort={sort===key?(ascending?'ascending':'descending'):'none'}>
        <StatisticExplanation label={key === 'headshots' ? t('statisticsPage.headshotCount') : t(`tournamentStats.${key}`)} explanation={t(`statisticsPage.help.${key === 'headshots' ? 'headshots' : deathmatch && key === 'kills' ? 'deathmatchKills' : key}`)} trigger={<Button type="button" variant="ghost" size="sm" onClick={()=>{setAscending(sort===key?!ascending:false);setSort(key)}} className="gap-1 px-2 text-xs">{key === 'headshots' ? t('statisticsPage.headshotCount') : t(`tournamentStats.${key}`)}<ArrowDownUp className="size-3"/></Button>}/>
      </th>)}</tr></thead><tbody>{sorted.map((p,index)=><tr key={p.userId} className="border-b last:border-0"><td className={columnPinClassName('start', 'whitespace-nowrap p-3')}><div className="flex items-center gap-2"><span className="w-5 shrink-0 text-center tabular-nums text-primary">{number(index+1)}</span><PlayerIdentity className="max-md:max-w-36" name={p.name} playerId={p.userId}/></div></td>{columns.map(key=><td key={key} className={columnPinClassName(key === 'rating' ? 'end' : undefined, 'p-2 text-center text-xs tabular-nums')}>{display(p.metrics[key],key==='kd'||key==='rating'?2:0,key==='hs'||key==='accuracy')}</td>)}</tr>)}</tbody></table></div>
      {!sorted.length&&<ContentState mode="empty" message={t('statisticsPage.states.PendingAnalysis')} />}
    </CardContent></Card>
    <Card className="min-w-0 border ring-0">
      <CardHeader><CardTitle>{t('statisticsPage.duelMatrix')}</CardTitle></CardHeader>
      <CardContent>
        <DuelMatrix
          rows={report.players.filter(p => deathmatch || p.team === 'Alpha').map(p => ({ id: p.userId, name: p.name }))}
          columns={report.players.filter(p => deathmatch || p.team === 'Bravo').map(p => ({ id: p.userId, name: p.name }))}
          pairs={(report.duels?.pairs ?? []).map(p => ({ ...p, kills: Number(p.kills), openingKills: Number(p.openingKills) }))}
          status={report.duels?.status ?? 'IncompleteEvidence'}
          labels={{
            player: t('tournamentStats.player'),
            caption: t('statisticsPage.duelLegend'),
            unavailable: t(report.duels?.status === 'PendingAnalysis' ? 'statisticsPage.states.PendingAnalysis' : 'statisticsPage.states.IncompleteEvidence'),
            empty: t('statisticsPage.noEligiblePlayer'),
          }}
        />
      </CardContent>
    </Card>
    {!deathmatch && <div className="grid min-w-0 items-stretch gap-3 xl:grid-cols-2">
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle className="flex items-center gap-1">{t('tournamentStats.comparison')}{titleHelp(t('tournamentStats.comparison'),t('statisticsPage.help.comparison'))}</CardTitle></CardHeader><CardContent className="flex flex-1 flex-col justify-between gap-3">
        <div className="flex justify-between text-sm font-semibold"><span className="text-sky-400">{t('operations.alpha')}</span><span className="text-primary">{t('operations.bravo')}</span></div>
        {comparisons.map(key=>{const a=report.teams.find(team=>team.team==='Alpha')?.metrics[key],b=report.teams.find(team=>team.team==='Bravo')?.metrics[key];const known=a?.status==='Complete'&&b?.status==='Complete'&&a.value!=null&&b.value!=null;const av=known?Number(a.value):0,bv=known?Number(b.value):0;return <div key={key} className="flex flex-col gap-1"><div className="flex items-center justify-between gap-2 text-xs"><span className="text-sky-400 tabular-nums">{display(a)}</span><span className="flex items-center gap-1 text-muted-foreground">{key==='utilityDamage'?t('statisticsPage.utilityDamageTitle'):t(`tournamentStats.${key}`)}{titleHelp(t(`tournamentStats.${key}`),t(`statisticsPage.help.${key}`))}</span><span className="text-primary tabular-nums">{display(b)}</span></div><div className="flex h-2 overflow-hidden rounded-full bg-muted" role="img" aria-label={display(a)+' / '+display(b)}>{known&&av+bv>0&&<svg className="size-full" viewBox="0 0 100 8" preserveAspectRatio="none"><rect width={100*av/(av+bv)} height="8" fill="var(--chart-2)"/><rect x={100*av/(av+bv)} width={100*bv/(av+bv)} height="8" fill="var(--primary)"/></svg>}</div></div>})}
      </CardContent></Card>
      <div className="flex min-w-0 flex-col gap-3">
        <Card className="min-w-0 border ring-0"><CardHeader><CardTitle className="flex items-center gap-1">{t('tournamentStats.progression')}{titleHelp(t('tournamentStats.progression'),t('statisticsPage.help.progression'))}</CardTitle>
          <fieldset className="flex flex-wrap gap-3 text-sm" aria-label={t('tournamentDetails.team')}>{(['Alpha','Bravo'] as const).map(team=><label key={team} className="flex cursor-pointer items-center gap-2"><input type="radio" name="performance-team" className="size-4 accent-primary" checked={chartTeam===team} onChange={()=>setChartTeam(team)}/>{t(team==='Alpha'?'operations.alpha':'operations.bravo')}</label>)}</fieldset>
          <div className="flex flex-wrap gap-1">{(['kills','kd','adr'] as const).map(key=><Button key={key} type="button" size="sm" variant={metric===key?'default':'outline'} aria-pressed={metric===key} onClick={()=>setMetric(key)}>{t(`tournamentStats.${key}`)}</Button>)}</div>
        </CardHeader><CardContent><ChartContainer config={chartConfig} className="h-56 w-full aspect-auto" dir="ltr"><LineChart accessibilityLayer data={chart}><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="map" tickLine={false} axisLine={false}/><YAxis width="auto" tickLine={false} axisLine={false} tickFormatter={v=>number(v,metric==='kd'?1:0)}/><ChartTooltip content={<ChartTooltipContent/>}/>{Object.keys(chartConfig).map(key=><Line key={key} dataKey={key} stroke={'var(--color-'+key+')'} strokeWidth={2} dot={{r:3}} connectNulls={false}/>)}</LineChart></ChartContainer><div className="flex flex-wrap gap-3 text-xs text-muted-foreground">{leaders.map((p,index)=><span key={p.userId} className="flex items-center gap-1.5"><span className={'size-2 rounded-full '+legendColors[index%5]}/>{p.name}</span>)}</div></CardContent></Card>
        {weaponReport}
      </div>
    </div>}
    {deathmatch && weaponReport}
    {results && <MatchBodyHeatmap results={results} deathmatch={deathmatch}/>}
    {results && <MatchTacticalReports results={results} deathmatch={deathmatch}/>}
  </div></TooltipProvider>
}
