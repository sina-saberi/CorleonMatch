import { useEffect, useRef, useState } from 'react'
import { ChartNoAxesColumn, Trophy, UsersRound, Crosshair, Map as MapIcon, Coins, Handshake, RotateCcw, ChevronDown, SlidersHorizontal } from 'lucide-react'
import { NavLink, Outlet } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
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
  const [filtersOpen,setFiltersOpen]=useState(false)
  const pageRef=useRef<HTMLDivElement>(null)
  useEffect(()=>{
    const page=pageRef.current
    if(!page || !filtersOpen) return
    let scroller: HTMLElement | null=page.parentElement
    while(scroller && !/(auto|scroll)/.test(getComputedStyle(scroller).overflowY)) scroller=scroller.parentElement
    const target=scroller ?? window
    let gestureUntil=0
    const markGesture=()=>{gestureUntil=performance.now()+800}
    const close=()=>{if(performance.now()<gestureUntil && window.matchMedia('(max-width: 767px)').matches) setFiltersOpen(false)}
    const gesture=(event:Event)=>{
      if(event.target instanceof Element && page.contains(event.target) && !event.target.closest('#report-filter-content, button, [role="listbox"], [role="dialog"]')) markGesture()
    }
    target.addEventListener('touchmove',gesture,{passive:true})
    target.addEventListener('wheel',gesture,{passive:true})
    target.addEventListener('scroll',close,{passive:true})
    return ()=>{target.removeEventListener('scroll',close);target.removeEventListener('touchmove',gesture);target.removeEventListener('wheel',gesture)}
  },[filtersOpen])
  const query=useHistoricalReports()
  const history=query.data??[]
  const tournaments=[...new Map(history.map(m=>[m.tournament,{id:m.tournament,name:m.tournamentName}])).values()]
  const maps=[...new Set(history.map(m=>m.map))]
  const matches=filterMatches(history,filters,resolveLanguage(i18n.resolvedLanguage)==='fa')
  const change=<K extends keyof ReportFilters>(key:K,value:ReportFilters[K])=>setFilters(old=>({...old,[key]:value}))
  const select=(key:'period'|'tournament'|'map'|'side',options:{value:string;label:string}[])=><div className="flex min-w-0 flex-col gap-2"><Label htmlFor={'report-'+key}>{t(`reports.${key}`)}</Label><Select value={filters[key]} dir={i18n.dir()} onValueChange={value=>setFilters(old=>({...old,[key]:value}))}><SelectTrigger id={'report-'+key} className="w-full data-[size=default]:h-9 bg-background dark:bg-background"><SelectValue/></SelectTrigger><SelectContent><SelectGroup>{options.map(option=><SelectItem key={option.value} value={option.value}>{option.label}</SelectItem>)}</SelectGroup></SelectContent></Select></div>
  const invalid=filters.period==='custom'&&!!filters.from&&!!filters.to&&filters.from>filters.to
  return <div ref={pageRef} className="flex min-w-0 flex-col gap-4">
    <header className="flex items-center gap-3"><div className="grid size-11 shrink-0 place-items-center rounded-xl border border-primary/25 bg-primary/10 text-primary"><ChartNoAxesColumn className="size-6"/></div><div><h1 className="text-2xl font-bold">{t('navigation.reports')}</h1><p className="text-sm text-muted-foreground">{t('reports.description')}</p></div></header>
    <nav aria-label={t('navigation.reports')} className="flex gap-1 overflow-x-auto rounded-xl border bg-card p-1 [scrollbar-width:thin]">{tabs.map(({key,icon:Icon})=><Button key={key} asChild variant="ghost" className="h-auto min-h-11 flex-1 shrink-0 gap-2 px-3 py-2 text-xs sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none dark:aria-[current=page]:hover:bg-primary"><NavLink to={key} end><Icon className="size-4"/>{t(`reports.${key}`)}</NavLink></Button>)}</nav>
    <div className="sticky -top-5 z-30 -mx-4 bg-background px-4 pt-5 pb-3"><Card className="gap-0 py-0 md:py-6 border bg-card shadow-sm ring-0"><Button type="button" variant="ghost" className="mx-2 h-11 justify-between md:hidden" aria-expanded={filtersOpen} aria-controls="report-filter-content" onClick={()=>setFiltersOpen(open=>!open)}><span className="flex items-center gap-2"><SlidersHorizontal className="size-4"/>{t('reports.filters', {defaultValue: resolveLanguage(i18n.resolvedLanguage)==='fa' ? 'فیلترها' : 'Filters'})}</span><ChevronDown className={`size-4 transition-transform ${filtersOpen ? 'rotate-180' : ''}`}/></Button><div id="report-filter-content" className={`grid transition-[grid-template-rows,opacity] duration-300 ease-in-out motion-reduce:transition-none ${filtersOpen ? 'grid-rows-[1fr] opacity-100' : 'grid-rows-[0fr] opacity-0'} md:grid-rows-[1fr] md:opacity-100`}><div className="min-h-0 overflow-hidden"><CardContent className={`flex flex-col gap-3 pt-3 pb-4 md:pt-0 md:pb-0 ${filtersOpen ? 'visible' : 'invisible'} md:visible`}>
      <div className="grid grid-cols-2 items-end gap-3 xl:grid-cols-[repeat(4,minmax(0,1fr))_auto]">
        {select('period',(['thisMonth','lastMonth','allTime','custom'] as const).map(value=>({value,label:t(`reports.${value}`)})))}
        {select('tournament',[{value:'all',label:t('reports.allTournaments')},...tournaments.map(c=>({value:c.id,label:c.name}))])}
        {select('map',[{value:'all',label:t('reports.allMaps')},...maps.map(value=>({value,label:value}))])}
        {select('side',[{value:'all',label:t('reports.bothSides')},{value:'t',label:t('reports.terrorist')},{value:'ct',label:t('reports.counterTerrorist')}])}
        <Button type="button" variant="outline" className="col-span-2 h-9 xl:col-span-1" onClick={()=>setFilters(defaultFilters)}><RotateCcw/>{t('reports.reset')}</Button>
      </div>
      {filters.period==='custom'&&<div className="grid gap-3 sm:grid-cols-2"><div className="flex flex-col gap-2"><Label htmlFor="report-from">{t('reports.from')}</Label><LocalizedDatePicker id="report-from" value={filters.from} onChange={v=>change('from',v)}/></div><div className="flex flex-col gap-2"><Label htmlFor="report-to">{t('reports.to')}</Label><LocalizedDatePicker id="report-to" value={filters.to} min={filters.from} onChange={v=>change('to',v)} invalid={invalid}/></div>{invalid&&<p className="text-sm text-destructive">{t('reports.invalidRange')}</p>}</div>}
    </CardContent></div></div></Card></div>
    {query.isPending?<p role="status">{t('common.loading')}</p>:query.isError?<p role="alert">{t('common.connectionError')}</p>:<Outlet context={matches}/>}
  </div>
}
