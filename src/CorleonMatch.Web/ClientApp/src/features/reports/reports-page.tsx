import { ContentState } from '@/components/organisms/content-state'
import { useRef, useState } from 'react'
import { Trophy, UsersRound, Crosshair, Map as MapIcon, Coins, Handshake, RotateCcw } from 'lucide-react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import { ReportSkeleton } from './report-skeleton'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { StickyReportFilters } from '@/components/organisms/sticky-report-filters'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { Label } from '@/components/ui/label'
import { LocalizedDatePicker } from '@/components/molecules/localized-date-picker'
import { resolveLanguage } from '@/localization/i18n'
import { defaultFilters, filterMatches, type ReportFilters } from './report-data'

import { useHistoricalReports } from './report-queries'

const tabs=[{key:'rankings',icon:Trophy},{key:'comparison',icon:UsersRound},{key:'weapons',icon:Crosshair},{key:'maps',icon:MapIcon},{key:'economy',icon:Coins},{key:'chemistry',icon:Handshake}] as const


export function ReportsPage(){
  const {t,i18n}=useTranslation()
  const [filters,setFilters]=useState<ReportFilters>(defaultFilters)
  const [minimum,setMinimum]=useState('1')
  const pageRef=useRef<HTMLDivElement>(null)
  const activeTab = useLocation().pathname.split('/').filter(Boolean).pop() ?? 'rankings'
  const chemistry=activeTab==='chemistry'
  const query=useHistoricalReports()
  const history=query.data??[]
  const tournaments=[...new Map(history.map(m=>[m.tournament,{id:m.tournament,name:m.tournamentName}])).values()]
  const maps=[...new Set(history.map(m=>m.map))]
  const matches=filterMatches(history,filters,resolveLanguage(i18n.resolvedLanguage)==='fa')
  const change=<K extends keyof ReportFilters>(key:K,value:ReportFilters[K])=>setFilters(old=>({...old,[key]:value}))
  const select=(key:'period'|'tournament'|'map'|'side',options:{value:string;label:string}[])=><div className="flex min-w-0 flex-col gap-2"><Label className="whitespace-nowrap" htmlFor={'report-'+key}>{t(`reports.${key}`)}</Label><Select value={filters[key]} dir={i18n.dir()} onValueChange={value=>setFilters(old=>({...old,[key]:value}))}><SelectTrigger id={'report-'+key} className="w-full data-[size=default]:h-9 bg-background dark:bg-background"><SelectValue/></SelectTrigger><SelectContent><SelectGroup>{options.map(option=><SelectItem key={option.value} value={option.value}>{option.label}</SelectItem>)}</SelectGroup></SelectContent></Select></div>
  const invalid=filters.period==='custom'&&!!filters.from&&!!filters.to&&filters.from>filters.to
  return <div ref={pageRef} className="flex min-w-0 flex-col">
    <div className="sticky top-0 z-30 shrink-0 flex flex-col gap-3 bg-background px-3 pt-3 pb-3 sm:px-5 sm:pt-5">
    <nav aria-label={t('navigation.reports')} className="flex gap-1 overflow-x-auto rounded-xl border bg-card p-1 [scrollbar-width:thin]">{tabs.map(({key,icon:Icon})=><Button key={key} asChild variant="ghost" className="h-auto min-h-11 flex-1 shrink-0 gap-2 px-3 py-2 text-xs sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none dark:aria-[current=page]:hover:bg-primary"><NavLink to={key} end><Icon className="size-4"/>{t(`reports.${key}`)}</NavLink></Button>)}</nav>
    <StickyReportFilters id="report-filter-content" label={t('reports.filters')} scopeRef={pageRef} sticky={false}>
      <div className={chemistry ? "grid grid-cols-2 items-end gap-3 md:grid-cols-3 2xl:grid-cols-[repeat(5,minmax(0,1fr))_auto]" : "grid grid-cols-2 items-end gap-3 xl:grid-cols-[repeat(4,minmax(0,1fr))_auto]"}>
        {select('period',(['thisMonth','lastMonth','allTime','custom'] as const).map(value=>({value,label:t(`reports.${value}`)})))}
        {select('tournament',[{value:'all',label:t('reports.allTournaments')},...tournaments.map(c=>({value:c.id,label:c.name}))])}
        {select('map',[{value:'all',label:t('reports.allMaps')},...maps.map(value=>({value,label:value}))])}
        {select('side',[{value:'all',label:t('reports.bothSides')},{value:'t',label:t('reports.terrorist')},{value:'ct',label:t('reports.counterTerrorist')}])}
        {chemistry&&<div className="flex min-w-0 flex-col gap-2"><Label className="whitespace-nowrap" htmlFor="report-shared-matches">{t('reports.minimumMatches')}</Label><Select value={minimum} onValueChange={setMinimum} dir={i18n.dir()}><SelectTrigger id="report-shared-matches" className="w-full data-[size=default]:h-9 bg-background dark:bg-background"><SelectValue/></SelectTrigger><SelectContent><SelectGroup>{['1','2','3','5','10'].map(value=><SelectItem key={value} value={value}>{new Intl.NumberFormat(i18n.language).format(Number(value))}</SelectItem>)}</SelectGroup></SelectContent></Select></div>}
        <Button type="button" variant="outline" className={chemistry ? "h-9 whitespace-nowrap" : "col-span-2 h-9 whitespace-nowrap xl:col-span-1"} onClick={()=>{setFilters(defaultFilters);if(chemistry)setMinimum('1')}}><RotateCcw/>{t('reports.reset')}</Button>
      </div>
      {filters.period==='custom'&&<div className="grid gap-3 sm:grid-cols-2"><div className="flex flex-col gap-2"><Label htmlFor="report-from">{t('reports.from')}</Label><LocalizedDatePicker id="report-from" value={filters.from} onChange={v=>change('from',v)}/></div><div className="flex flex-col gap-2"><Label htmlFor="report-to">{t('reports.to')}</Label><LocalizedDatePicker id="report-to" value={filters.to} min={filters.from} onChange={v=>change('to',v)} invalid={invalid}/></div>{invalid&&<p className="text-sm text-destructive">{t('reports.invalidRange')}</p>}</div>}
    </StickyReportFilters>
    </div>
    <div className="min-w-0 px-3 pb-3 sm:px-5 sm:pb-5">
    {query.isPending?<ReportSkeleton tab={activeTab} />:query.isError?<ContentState mode="error" message={t('common.connectionError')} />:<Outlet context={chemistry ? {matches,minimum} : matches}/>}
    </div>
  </div>
}
