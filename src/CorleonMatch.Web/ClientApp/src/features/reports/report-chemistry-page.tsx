// TODO(BACKEND_REPORT): this report remains empty until real report data is bound. Cross-tournament official rankings, economy, weapon and chemistry aggregates are unavailable; do not treat these values as match results. Live draft map results are bound in tournament-matches-page and tournament-statistics-page.
import { useState } from 'react'
import { Handshake, Trophy, UsersRound, TrendingUp } from 'lucide-react'
import { useOutletContext, Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import type { ReportMatch } from './report-data'
import { chemistryReport, pairId } from './report-chemistry-data'

const columns=['pair','together','pairWins','pairWinRate','combinedKd'] as const
type Column=typeof columns[number]
type Pair=ReturnType<typeof chemistryReport>['pairs'][number]
const shade=(v:number)=>v>=.8?'bg-emerald-500/45 text-emerald-100':v>=.6?'bg-emerald-500/25 text-emerald-200':v>=.4?'bg-primary/20 text-primary':v>=.2?'bg-red-500/20 text-red-200':'bg-red-500/35 text-red-100'

export function ReportChemistryPage(){
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const matches=useOutletContext<ReportMatch[]>()
  const report=chemistryReport(matches)
  const [minimum,setMinimum]=useState('1')
  const [selection,setSelection]=useState('')
  const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'pairWinRate',asc:false})
  const n=(v:number,digits=0)=>formatNumber(v,language,{minimumFractionDigits:digits,maximumFractionDigits:digits})
  const pct=(v:number)=>formatNumber(v,language,{style:'percent',maximumFractionDigits:1})
  const pairs=report.pairs.filter(p=>p.together>=Number(minimum))
  const best=pairs[0]
  const experienced=[...pairs].sort((a,b)=>b.together-a.together||b.pairWinRate-a.pairWinRate)[0]
  const selected=pairs.find(p=>p.id===selection)??best
  const lookup=new Map(pairs.map(p=>[p.id,p]))
  const totalTogether=pairs.reduce((s,p)=>s+p.together,0)
  const average=totalTogether?pairs.reduce((s,p)=>s+p.pairWins,0)/totalTogether:0
  const rows=[...pairs].sort((a,b)=>{
    const x=sort.key==='pair'?a.first.name+' '+a.second.name:a[sort.key],y=sort.key==='pair'?b.first.name+' '+b.second.name:b[sort.key]
    return (typeof x==='string'?x.localeCompare(String(y),language):x-Number(y))*(sort.asc?1:-1)
  })
  const identity=(p:Pair)=><div className="flex flex-wrap items-center gap-1"><PlayerIdentity name={p.first.name} playerId={p.first.id} avatar={p.first.avatar}/><span className="text-xs text-muted-foreground">&</span><PlayerIdentity name={p.second.name} playerId={p.second.id} avatar={p.second.avatar}/></div>
  const choose=(id:string)=>setSelection(id)
  return <div className="flex min-w-0 flex-col gap-4">
    <Card className="border ring-0"><CardContent className="flex flex-wrap items-center justify-between gap-3"><span className="text-sm font-medium">{t('reports.minimumMatches')}</span><Select value={minimum} onValueChange={setMinimum} dir={i18n.dir()}><SelectTrigger className="min-w-32" aria-label={t('reports.minimumMatches')}><SelectValue/></SelectTrigger><SelectContent><SelectGroup>{['1','2','3','5','10'].map(v=><SelectItem key={v} value={v}>{n(Number(v))}</SelectItem>)}</SelectGroup></SelectContent></Select></CardContent></Card>
    <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
      <Card className="gap-2 border p-4 ring-0"><div className="flex items-center justify-between"><span className="text-xs text-muted-foreground">{t('reports.partnerships')}</span><Handshake className="size-5 text-primary"/></div><strong className="text-3xl tabular-nums">{n(pairs.length)}</strong></Card>
      <Card className="gap-2 border p-4 ring-0"><div className="flex items-center justify-between"><span className="text-xs text-muted-foreground">{t('reports.averagePairWinRate')}</span><TrendingUp className="size-5 text-primary"/></div><strong className="text-3xl tabular-nums">{pairs.length?pct(average):'—'}</strong></Card>
      {([{key:'bestDuo',pair:best,icon:Trophy,metric:best?pct(best.pairWinRate):'—'},{key:'mostPlayedDuo',pair:experienced,icon:UsersRound,metric:experienced?n(experienced.together):'—'}] as const).map(({key,pair,icon:Icon,metric})=><Card key={key} className="min-w-0 gap-2 border p-4 ring-0"><div className="flex items-center justify-between gap-2"><span className="text-xs text-muted-foreground">{t(`reports.${key}`)}</span><Icon className="size-5 shrink-0 text-primary"/></div><strong className="text-2xl tabular-nums text-primary">{metric}</strong>{pair&&identity(pair)}</Card>)}
    </div>
    {!pairs.length?<Card className="border ring-0"><CardContent className="flex flex-col items-center gap-3 py-12 text-muted-foreground"><Handshake className="size-9"/>{t('reports.noPairs')}</CardContent></Card>:<>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.chemistryMatrix')}</CardTitle><div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">{t('reports.low')}{[0,.25,.5,.75,1].map(v=><span key={v} className={'h-3 w-6 rounded '+shade(v)}/>)}{t('reports.high')}</div></CardHeader><CardContent><div className="overflow-x-auto [scrollbar-width:thin]"><table className="mx-auto border-separate border-spacing-1 text-xs"><thead><tr><th scope="col" className="min-w-28 p-2 text-start">{t('reports.player')}</th>{report.players.map(p=><th key={p.id} scope="col" className="min-w-16 max-w-24 p-2 text-center font-medium" title={p.name}><span className="block truncate">{p.name}</span></th>)}</tr></thead><tbody>{report.players.map(p=><tr key={p.id}><th scope="row" className="text-start font-normal"><PlayerIdentity name={p.name} playerId={p.id} avatar={p.avatar}/></th>{report.players.map(q=>{const pair=lookup.get(pairId(p.id,q.id));return <td key={q.id}>{pair?<button type="button" onClick={()=>choose(pair.id)} title={p.name+' / '+q.name+' · '+pct(pair.pairWinRate)+' · '+n(pair.together)+' '+t('reports.together')} aria-pressed={selected?.id===pair.id} className={'flex h-12 w-full min-w-16 flex-col items-center justify-center rounded-md tabular-nums transition-opacity hover:opacity-80 focus-visible:outline-2 focus-visible:outline-primary '+shade(pair.pairWinRate)+(selected?.id===pair.id?' ring-2 ring-primary':'')}><strong>{pct(pair.pairWinRate)}</strong><span className="text-[10px] opacity-80">{n(pair.together)}</span></button>:<span className="flex h-12 min-w-16 items-center justify-center rounded-md bg-muted/40 text-muted-foreground">—</span>}</td>})}</tr>)}</tbody></table></div></CardContent></Card>
      <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.pairLeaderboard')}</CardTitle></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[700px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key=><SortableColumnHeader key={key} label={t(`reports.${key}`)} className={key==='pair'?'text-start':'text-center'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='pair'}))}/>)}</tr></thead><tbody>{rows.map(p=><tr key={p.id} className={'border-b last:border-0 '+(p.id===selected?.id?'bg-primary/5':'')}><td className="p-2"><div className="flex items-center gap-2">{identity(p)}<Button size="sm" variant="ghost" aria-pressed={p.id===selected?.id} onClick={()=>choose(p.id)} aria-label={t('reports.selectPair')}><Handshake className="size-4"/></Button></div></td><td className="text-center tabular-nums">{n(p.together)}</td><td className="text-center tabular-nums">{n(p.pairWins)}</td><td className="text-center font-medium tabular-nums text-primary">{pct(p.pairWinRate)}</td><td className="text-center tabular-nums">{n(p.combinedKd,2)}</td></tr>)}</tbody></table></CardContent></Card>
      {selected&&<Card className="min-w-0 border ring-0"><CardHeader><div className="flex flex-wrap items-center justify-between gap-3"><CardTitle>{t('reports.pairHistory')}</CardTitle><Select value={selected.id} onValueChange={choose} dir={i18n.dir()}><SelectTrigger className="max-w-full min-w-40" aria-label={t('reports.selectPair')}><SelectValue/></SelectTrigger><SelectContent className="max-h-[min(16rem,var(--radix-select-content-available-height))]"><SelectGroup>{pairs.map(p=><SelectItem key={p.id} value={p.id}>{p.first.name} & {p.second.name}</SelectItem>)}</SelectGroup></SelectContent></Select></div></CardHeader><CardContent className="flex flex-col gap-3"><div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border bg-background/30 p-3">{identity(selected)}<span className="font-semibold tabular-nums text-primary">{pct(selected.pairWinRate)}</span></div><div className="overflow-x-auto"><table className="w-full min-w-[560px] text-sm"><thead><tr className="border-b text-muted-foreground">{['tournament','map','result','teamComposition'].map(key=><th key={key} scope="col" className="p-2 text-start font-medium">{t(`reports.${key as 'tournament'|'map'|'result'|'teamComposition'}`)}</th>)}</tr></thead><tbody>{[...selected.history].reverse().map(team=><tr key={team.id} className="border-b last:border-0"><td className="p-2"><Link to={'/tournaments/'+team.match.tournament+'/matches'} className="text-primary hover:underline">{formatDateTime(team.match.date,language,'shortDate')}</Link></td><td className="p-2">{team.match.map}</td><td className={'p-2 font-medium '+(team.won?'text-emerald-400':'text-destructive')}>{t(team.won?'reports.victory':'reports.defeat')}</td><td className="p-2"><div className="flex flex-wrap gap-1">{team.players.map(p=><PlayerIdentity key={p.id} name={p.name} playerId={p.id} avatar={p.avatar}/>)}</div></td></tr>)}</tbody></table></div></CardContent></Card>}
    </>}
    {report.teams.length>0&&<Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('reports.teamResults')}</CardTitle></CardHeader><CardContent className="grid gap-3 xl:grid-cols-2">{[...matches].reverse().map(m=><div key={m.id} className="rounded-xl border bg-background/20 p-3"><div className="mb-3 flex items-center justify-between gap-2"><strong>{m.map}</strong><Link to={'/tournaments/'+m.tournament+'/matches'} className="text-xs text-muted-foreground hover:text-primary">{formatDateTime(m.date,language,'shortDate')}</Link></div><div className="grid gap-3 sm:grid-cols-2">{report.teams.filter(team=>team.match.id===m.id).map(team=><div key={team.id} className="flex min-w-0 flex-col gap-2 rounded-lg border p-2"><div className="flex items-center justify-between gap-2"><strong className="text-xs">{t('reports.team')} {team.team===0?'Alpha':'Bravo'}</strong><span className={'text-xs font-medium '+(team.won?'text-emerald-400':'text-destructive')}>{t(team.won?'reports.victory':'reports.defeat')}</span></div>{team.players.map(p=><PlayerIdentity key={p.id} name={p.name} playerId={p.id} avatar={p.avatar}/>)}</div>)}</div></div>)}</CardContent></Card>}
  </div>
}
