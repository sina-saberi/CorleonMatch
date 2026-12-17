// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'
import { usePlayerPreviewStore } from './player-preview-store'
import { playerReport } from './player-report-data'

export function PlayerPerformancePage(){
  const {player}=usePlayerProfile()
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const [best,setBest]=useState(false)
  const players=usePlayerPreviewStore(s=>s.players)
  const reports=players.filter(p=>p.matches>0).map(playerReport)
  const r=playerReport(player)
  const groups=[{title:'combat',items:[['kills',player.kills],['deaths',player.deaths],['assists',r.assists],['adr',r.adr]]},{title:'aim',items:[['accuracy',r.accuracy],['headshots',r.headshots],['opening',r.opening],['clutchRate',r.clutchRate]]},{title:'utility',items:[['utilityDamage',r.utilityDamage],['flashes',r.flashes],['plants',r.plants],['defuses',r.defuses]]},{title:'teamplay',items:[['trades',r.trades],['friendlyFire',r.friendlyFire],['spending',r.spending]]}] as const
  const metrics=['headshots','adr','clutchRate','opening','accuracy'] as const
  return <div className="flex min-w-0 flex-col gap-3">
    <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">{groups.map(g=><Card key={g.title} className="border ring-0"><CardHeader><CardTitle>{t(`profile.${g.title}`)}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3">{g.items.map(([key,v])=><div key={key} className="flex items-center justify-between gap-2 text-sm"><span className="text-muted-foreground">{t(`profile.${key}`)}</span><strong className="tabular-nums">{formatNumber(['accuracy','headshots','opening','clutchRate'].includes(key)?v/100:v,language,['accuracy','headshots','opening','clutchRate'].includes(key)?{style:'percent'}:undefined)}</strong></div>)}</CardContent></Card>)}</div>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('profile.comparison')}</CardTitle><div className="flex flex-wrap gap-2"><Button size="sm" variant={!best?'default':'outline'} onClick={()=>setBest(false)}>{t('profile.average')}</Button><Button size="sm" variant={best?'default':'outline'} onClick={()=>setBest(true)}>{t('profile.best')}</Button></div></CardHeader><CardContent className="grid gap-5 lg:grid-cols-2">{metrics.map(key=>{const values=reports.map(x=>x[key]);const compare=values.length?(best?Math.max(...values):Math.round(values.reduce((a,b)=>a+b,0)/values.length)):0;const max=key==='adr'?120:100;return <div key={key} className="flex flex-col gap-2"><span className="text-sm font-medium">{t(`profile.${key}`)}</span>{[r[key],compare].map((v,i)=><div key={i} className="flex items-center gap-2"><div className="relative h-2 flex-1 overflow-hidden rounded-full bg-muted"><progress max={max} value={v} aria-label={i?t(best?'profile.best':'profile.average'):player.name} className={`absolute inset-0 size-full appearance-none [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:rounded-full ${i?'[&::-webkit-progress-value]:bg-muted-foreground [&::-moz-progress-bar]:bg-muted-foreground':'[&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary'}`}/></div><span className="w-12 text-end text-xs tabular-nums">{formatNumber(key==='adr'?v:v/100,language,key==='adr'?undefined:{style:'percent'})}</span></div>)}</div>})}</CardContent></Card>
  </div>
}
