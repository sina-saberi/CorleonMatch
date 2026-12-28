import type { ReactNode } from 'react'
import type { ParseKeys } from 'i18next'
import type { en } from '@/localization/en'

import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'

// Skeleton headings are plain labels; messages requiring interpolation need values.
type ReportLabel = {
  [K in keyof typeof en.reports]: typeof en.reports[K] extends string
    ? typeof en.reports[K] extends `${string}{{${string}` ? never : K
    : never
}[keyof typeof en.reports]

const repeat = (count: number, render: (i: number) => ReactNode) => Array.from({ length: count }, (_, i) => render(i))
const Block = ({ className = '' }: { className?: string }) => <div className={'rounded bg-muted ' + className} />
const Identity = () => <div className="flex items-center gap-2"><Block className="size-8 shrink-0 rounded-full" /><Block className="h-4 w-24" /></div>
const PairGrid = ({ children }: { children: ReactNode }) => <div className="grid min-w-0 gap-3 xl:grid-cols-2">{children}</div>

function Panel({ title, children, controls }: { title: ParseKeys; children: ReactNode; controls?: ReactNode }) {
  const { t } = useTranslation()
  return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t(title)}</CardTitle>{controls}</CardHeader><CardContent>{children}</CardContent></Card>
}

function Metrics({ labels, variant = 'number', grid = 'grid-cols-2 xl:grid-cols-4' }: { labels: readonly ReportLabel[]; variant?: 'number' | 'weapon' | 'map' | 'pair'; grid?: string }) {
  const { t } = useTranslation()
  return <div className={'grid gap-3 ' + grid}>{labels.map((label, i) => <Card key={label} className="min-w-0 gap-2 border p-4 ring-0"><div className="flex items-center justify-between gap-2"><span className="text-sm text-muted-foreground">{t(`reports.${label}`)}</span><Block className="size-5" /></div>{variant === 'weapon' && i < 3 ? <div className="flex items-center gap-3"><Block className="h-10 w-24" /><div className="space-y-2"><Block className="h-3 w-16" /><Block className="h-6 w-12" /></div></div> : <Block className="h-9 w-20" />}{variant === 'map' && i > 1 && <Block className="h-3 w-20" />}{variant === 'pair' && i > 1 && <Identity />}{variant === 'weapon' && i === 3 && <Block className="h-3 w-20" />}</Card>)}</div>
}

function Chart({ title, kind = 'bar', height = 'h-56', legend = false }: { title: ReportLabel; kind?: 'bar' | 'line' | 'horizontal' | 'donut'; height?: string; legend?: boolean }) {
  return <Panel title={`reports.${title}`}>{legend && <div className="mb-3 flex gap-3"><Block className="h-3 w-20" /><Block className="h-3 w-20" /></div>}{kind === 'donut' ? <div className="grid items-center gap-3 sm:grid-cols-2"><div className="grid h-52 place-items-center"><div className="size-40 rounded-full border-[30px] border-muted" /></div><div className="space-y-3">{repeat(5,i=><Block key={i} className="h-4 w-full" />)}</div></div> : <div className={'relative flex gap-3 border-b border-s border-muted p-3 ' + height}>{kind === 'line' ? <svg viewBox="0 0 300 100" preserveAspectRatio="none" className="size-full text-muted"><path d="M0 75 L45 55 L90 65 L135 30 L180 45 L225 20 L300 35 M0 90 L45 80 L90 45 L135 60 L180 30 L225 50 L300 15" fill="none" stroke="currentColor" strokeWidth="3" /></svg> : kind === 'horizontal' ? <div className="flex w-full flex-col justify-evenly gap-2">{repeat(8,i=><div key={i} className="flex items-center gap-3"><Block className="h-3 w-16" /><div className="h-4 rounded bg-muted" style={{width: (75-i*7)+'%'}} /></div>)}</div> : <div className="flex w-full items-end justify-around gap-3">{repeat(6,i=><div key={i} className="w-full max-w-16 rounded-t bg-muted" style={{height: [45,70,35,85,55,65][i]+'%'}} />)}</div>}</div>}</Panel>
}

function Table({ title, columns, rows = 6, identity = 'player', controls, before }: { title: ParseKeys; columns: readonly ReportLabel[]; rows?: number; identity?: 'player' | 'weapon' | 'pair' | 'none'; controls?: ReactNode; before?: ReactNode }) {
  const { t } = useTranslation()
  return <Panel title={title} controls={controls}>{before}<div className="overflow-x-auto"><table className="w-full min-w-[560px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(c=><th key={c} className="p-2 text-start font-medium">{t(`reports.${c}`)}</th>)}</tr></thead><tbody>{repeat(rows,i=><tr key={i} className="border-b last:border-0">{columns.map((c,j)=><td key={c} className="p-2">{(c==='player'||c==='pair') && identity!=='none' ? <div className="flex gap-2"><Identity />{identity==='pair'&&<Identity />}</div> : c==='weapon' && identity==='weapon' ? <div className="flex items-center gap-3"><Block className="h-8 w-20" /><Block className="h-4 w-16" /></div> : <Block className={'h-3 '+(j===0?'w-20':'mx-auto w-10')} />}</td>)}</tr>)}</tbody></table></div></Panel>
}

function Matrix({ title }: { title: ParseKeys }) {
  return <Panel title={title}><div className="overflow-x-auto"><div className="mx-auto grid w-max grid-cols-[9rem_repeat(6,4rem)] gap-1"><div />{repeat(6,i=><Block key={'h'+i} className="mx-1 my-2 h-3" />)}{repeat(6,i=><div key={i} className="contents"><Identity />{repeat(6,j=><Block key={j} className="h-12" />)}</div>)}</div></div></Panel>
}
const search = <Block className="h-9 w-full max-w-sm" />
const selector = <Block className="h-9 w-40" />
const playerColumns = ['player','kills','shots','hits','accuracy','headshots','killsPer100Shots'] as const

export function ReportSkeleton({ tab }: { tab: string }) {
  const { t } = useTranslation()
  let content: ReactNode
  switch(tab) {
    case 'comparison':
      content = <><Panel title="reports.selectPlayers" controls={<Block className="h-4 w-48" />}><div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">{repeat(2,i=><div key={i} className="space-y-3 rounded-xl border p-3"><Identity /><div className="grid grid-cols-2 gap-3 border-t pt-3"><Block className="h-10" /><Block className="h-10" /></div></div>)}<div className="grid min-h-28 place-items-center rounded-xl border border-dashed">{selector}</div></div></Panel><Matrix title="statisticsPage.duelMatrix" /><PairGrid><Table title="reports.verifiedPerformance" columns={['metric','player','rating']} rows={5} identity="none" /><Chart title="combat" height="h-72" legend /></PairGrid><Table title="reports.metricComparison" columns={['metric','player','rating']} rows={10} identity="none" /><Chart title="ratingProgression" kind="line" height="h-72" legend /></>
      break
    case 'weapons':
      content = <><Metrics labels={['mostPopular','mostAccurate','highestHeadshots','weaponVariety']} variant="weapon" grid="sm:grid-cols-2 xl:grid-cols-4" /><PairGrid><Chart title="killDistribution" kind="horizontal" height="h-64" /><Chart title="categoryDistribution" kind="donut" /></PairGrid><Table title="reports.weaponPerformance" columns={['weapon',...playerColumns.slice(1),'killShare','users']} identity="weapon" controls={<div className="flex gap-2">{search}{selector}</div>} /><Table title="reports.weaponSpecialists" columns={playerColumns} controls={selector} before={<div className="mb-4 flex items-center gap-4 rounded-lg border p-3"><Block className="h-14 w-32" /><Block className="h-8 w-24" /><Identity /></div>} /></>
      break
    case 'maps':
      content = <><Metrics labels={['mapsPlayed','totalMatches','mostPlayedMap','mostCombat']} variant="map" /><div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">{repeat(3,i=><Card key={i} className="overflow-hidden border py-0 ring-0"><div className="flex h-36 items-end justify-between bg-muted/40 p-4"><Block className="h-6 w-28" /><Block className="h-5 w-12" /></div><CardContent className="grid grid-cols-3 gap-3 pb-4">{repeat(3,j=><Block key={j} className="h-10" />)}</CardContent></Card>)}</div><PairGrid><Chart title="mapActivity" /><Chart title="sideKills" legend /></PairGrid><Table title="reports.mapSpecialists" columns={['player','matches','kills','deaths','kd','winRate','rating']} controls={selector} before={<div className="mb-4 grid gap-3 rounded-xl border p-4 sm:grid-cols-2">{repeat(2,i=><div key={i} className="space-y-2"><Block className="h-4 w-24" /><Block className="h-2 w-full" /><Block className="h-3 w-20" /></div>)}</div>} /><Card className="border p-4 ring-0"><Block className="h-5 w-40" /><Block className="aspect-square w-full max-w-lg self-center" /></Card></>
      break
    case 'economy':
      content = <><Metrics labels={['totalSpending','averagePurchase','costPerKill']} grid="sm:grid-cols-3" /><Chart title="spendingByMatch" /><PairGrid>{(['spendingDistribution','purchaseHabits'] as const).map(title=><Panel key={title} title={`reports.${title}`}><div className="space-y-3">{repeat(4,i=><div key={i} className="flex justify-between"><Block className="h-4 w-28" /><Block className="h-4 w-16" /></div>)}</div></Panel>)}</PairGrid><Table title="reports.economyLeaderboard" columns={['player','coveredPlayerRounds','spending','averagePurchase','kills','costPerKill']} /></>
      break
    case 'chemistry':
      content = <><Metrics labels={['partnerships','averagePairWinRate','bestDuo','mostPlayedDuo']} variant="pair" grid="sm:grid-cols-2 xl:grid-cols-4" /><Matrix title="reports.chemistryMatrix" /><Table title="reports.pairLeaderboard" columns={['pair','together','pairWins','pairWinRate','combinedKd']} identity="pair" /><Table title="reports.pairHistory" columns={['tournament','map','result','teamComposition']} controls={selector} /><Panel title="reports.teamResults"><PairGrid>{repeat(2,i=><div key={i} className="grid grid-cols-2 gap-3 rounded-xl border p-3">{repeat(2,j=><div key={j} className="space-y-2 rounded-lg border p-2">{repeat(5,k=><Identity key={k} />)}</div>)}</div>)}</PairGrid></Panel></>
      break
    default:
      content = <><Metrics labels={['activePlayers','totalMatches','totalKills','averageRating']} /><div className="grid gap-3 md:grid-cols-3">{repeat(3,i=><Card key={i} className="gap-3 border p-4 ring-0"><div className="flex items-center justify-between"><span className="text-xs text-muted-foreground">{t((['reports.rankOne','reports.rankTwo','reports.rankThree'] as const)[i])}</span><Block className="size-8" /></div><Identity /><div className="grid grid-cols-3 gap-2 border-t pt-3">{repeat(3,j=><div key={j} className="space-y-1"><Block className="h-3 w-12" /><Block className="h-6 w-10" /></div>)}</div></Card>)}</div><PairGrid><Chart title="ratingProgression" kind="line" height="h-60" legend /><Chart title="performance" height="h-60" legend /></PairGrid><Table title="reports.leaderboard" columns={['rank','player','matches','wins','kills','deaths','averageKills','kd','winRate','rating','change']} controls={search} /></>
  }
  return <div role="status" aria-busy="true" aria-label={t('common.loading')}><div aria-hidden="true" className="flex min-w-0 flex-col gap-4 motion-safe:animate-pulse">{content}</div></div>
}
