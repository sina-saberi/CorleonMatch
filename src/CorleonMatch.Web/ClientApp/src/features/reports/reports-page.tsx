// TODO(BACKEND_REPORT): this report remains empty until real report data is bound. Cross-tournament official rankings, economy, weapon and chemistry aggregates are unavailable; do not treat these values as match results. Live draft map results are bound in tournament-matches-page and tournament-statistics-page.
import { useState } from 'react'
import { ChartNoAxesColumn, Trophy, UsersRound, Crosshair, Map, Coins, Handshake, RotateCcw } from 'lucide-react'
import { NavLink, Outlet } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { Label } from '@/components/ui/label'
import { LocalizedDatePicker } from '@/components/molecules/localized-date-picker'
import { usePlayerPreviewStore } from '@/features/players/player-preview-store'
import { useTournamentPreviewStore } from '@/features/tournaments/tournament-preview-store'
import { resolveLanguage } from '@/localization/i18n'
import { defaultFilters, filterMatches, reportMatches, type ReportFilters } from './report-data'

const tabs=[{key:'rankings',icon:Trophy},{key:'comparison',icon:UsersRound},{key:'weapons',icon:Crosshair},{key:'maps',icon:Map},{key:'economy',icon:Coins},{key:'chemistry',icon:Handshake}] as const


export function ReportsPage(){
  const {t,i18n}=useTranslation()
  const [filters,setFilters]=useState<ReportFilters>(defaultFilters)
  const players=usePlayerPreviewStore(s=>s.players)
  const tournaments=useTournamentPreviewStore(s=>s.tournaments)
  const maps=[...new Set(tournaments.flatMap(c=>c.maps))]
  const matches=filterMatches(reportMatches(players,tournaments),filters,resolveLanguage(i18n.resolvedLanguage)==='fa')
  const change=<K extends keyof ReportFilters>(key:K,value:ReportFilters[K])=>setFilters(old=>({...old,[key]:value}))
  const select=(key:'period'|'tournament'|'map'|'side',options:{value:string;label:string}[])=><div className="flex min-w-0 flex-col gap-2"><Label htmlFor={'report-'+key}>{t(`reports.${key}`)}</Label><Select value={filters[key]} dir={i18n.dir()} onValueChange={value=>setFilters(old=>({...old,[key]:value}))}><SelectTrigger id={'report-'+key} className="w-full data-[size=default]:h-9 bg-background dark:bg-background"><SelectValue/></SelectTrigger><SelectContent><SelectGroup>{options.map(option=><SelectItem key={option.value} value={option.value}>{option.label}</SelectItem>)}</SelectGroup></SelectContent></Select></div>
  const invalid=filters.period==='custom'&&!!filters.from&&!!filters.to&&filters.from>filters.to
  return <div className="flex min-w-0 flex-col gap-4">
    <header className="flex items-center gap-3"><div className="grid size-11 shrink-0 place-items-center rounded-xl border border-primary/25 bg-primary/10 text-primary"><ChartNoAxesColumn className="size-6"/></div><div><h1 className="text-2xl font-bold">{t('navigation.reports')}</h1><p className="text-sm text-muted-foreground">{t('reports.description')}</p></div></header>
    <nav aria-label={t('navigation.reports')} className="flex gap-1 overflow-x-auto rounded-xl border bg-card p-1 [scrollbar-width:thin]">{tabs.map(({key,icon:Icon})=><Button key={key} asChild variant="ghost" className="h-auto min-h-11 flex-1 shrink-0 gap-2 px-3 py-2 text-xs sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none dark:aria-[current=page]:hover:bg-primary"><NavLink to={key} end><Icon className="size-4"/>{t(`reports.${key}`)}</NavLink></Button>)}</nav>
    <Card className="border ring-0"><CardContent className="flex flex-col gap-3">
      <div className="grid grid-cols-2 items-end gap-3 xl:grid-cols-[repeat(4,minmax(0,1fr))_auto]">
        {select('period',(['thisMonth','lastMonth','allTime','custom'] as const).map(value=>({value,label:t(`reports.${value}`)})))}
        {select('tournament',[{value:'all',label:t('reports.allTournaments')},...tournaments.filter(c=>c.completedMatches>0).map(c=>({value:c.id,label:c.name}))])}
        {select('map',[{value:'all',label:t('reports.allMaps')},...maps.map(value=>({value,label:value}))])}
        {select('side',[{value:'all',label:t('reports.bothSides')},{value:'t',label:t('reports.terrorist')},{value:'ct',label:t('reports.counterTerrorist')}])}
        <Button type="button" variant="outline" className="col-span-2 h-9 xl:col-span-1" onClick={()=>setFilters(defaultFilters)}><RotateCcw/>{t('reports.reset')}</Button>
      </div>
      {filters.period==='custom'&&<div className="grid gap-3 sm:grid-cols-2"><div className="flex flex-col gap-2"><Label htmlFor="report-from">{t('reports.from')}</Label><LocalizedDatePicker id="report-from" value={filters.from} onChange={v=>change('from',v)}/></div><div className="flex flex-col gap-2"><Label htmlFor="report-to">{t('reports.to')}</Label><LocalizedDatePicker id="report-to" value={filters.to} min={filters.from} onChange={v=>change('to',v)} invalid={invalid}/></div>{invalid&&<p className="text-sm text-destructive">{t('reports.invalidRange')}</p>}</div>}
    </CardContent></Card>
    <Outlet context={matches}/>
  </div>
}
