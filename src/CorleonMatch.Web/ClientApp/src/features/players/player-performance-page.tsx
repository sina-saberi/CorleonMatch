import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'

export function PlayerPerformancePage(){
  const {player,career,careerPlayers}=usePlayerProfile()
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const [best,setBest]=useState(false)
  const groups=[
    {title:'combat',items:[['kills',career?.kills],['deaths',career?.deaths],['assists',career?.assists],['adr',career?.adr]]},
    {title:'aim',items:[['accuracy',career?.accuracy],['headshots',career?.headshots],['opening',null],['clutchRate',career?.clutchRate]]},
    {title:'utility',items:[['utilityDamage',career?.utilityDamage],['flashes',null],['plants',career?.plants],['defuses',null]]},
    {title:'teamplay',items:[['trades',null],['friendlyFire',null],['spending',null]]},
  ] as const
  const metrics=['headshots','adr','clutchRate','opening','accuracy'] as const
  const percentages=new Set<string>(['accuracy','headshots','opening','clutchRate'])
  const display=(key:string,value:number|null|undefined)=>value==null?'—':formatNumber(value,language,percentages.has(key)?{style:'percent',maximumFractionDigits:1}:{maximumFractionDigits:key==='adr'?1:0})
  return <div className="flex min-w-0 flex-col gap-3">
    <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">{groups.map(g=><Card key={g.title} className="border ring-0"><CardHeader><CardTitle>{t(`profile.${g.title}`)}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3">{g.items.map(([key,value])=><div key={key} className="flex items-center justify-between gap-2 text-sm"><span className="text-muted-foreground">{t(`profile.${key}`)}</span><strong className="tabular-nums">{display(key,value)}</strong></div>)}</CardContent></Card>)}</div>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('profile.comparison')}</CardTitle><div className="flex flex-wrap gap-2"><Button size="sm" variant={!best?'default':'outline'} onClick={()=>setBest(false)}>{t('profile.average')}</Button><Button size="sm" variant={best?'default':'outline'} onClick={()=>setBest(true)}>{t('profile.best')}</Button></div></CardHeader><CardContent className="grid gap-5 lg:grid-cols-2">{metrics.map(key=>{
      const current=key==='opening'?null:career?.[key]??null
      const values=key==='opening'?[]:careerPlayers.flatMap(p=>p[key]==null?[]:[p[key]])
      const compare=values.length?(best?Math.max(...values):values.reduce((sum,v)=>sum+v,0)/values.length):null
      const max=percentages.has(key)?1:Math.max(120,current??0,compare??0)
      return <div key={key} className="flex flex-col gap-2"><span className="text-sm font-medium">{t(`profile.${key}`)}</span>{[current,compare].map((value,index)=><div key={index} className="flex items-center gap-2"><div className="relative h-2 flex-1 overflow-hidden rounded-full bg-muted">{value!=null&&<progress max={max} value={value} aria-label={index?t(best?'profile.best':'profile.average'):player.displayName} className={`absolute inset-0 size-full appearance-none [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:rounded-full ${index?'[&::-webkit-progress-value]:bg-muted-foreground [&::-moz-progress-bar]:bg-muted-foreground':'[&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary'}`}/>}</div><span className="w-16 text-end text-xs tabular-nums">{display(key,value)}</span></div>)}</div>
    })}</CardContent></Card>
  </div>
}
