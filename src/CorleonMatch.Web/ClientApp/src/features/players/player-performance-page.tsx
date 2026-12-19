// The historical report supplies basic combat totals. Additional career metrics are unavailable until their aggregation is implemented.
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'



export function PlayerPerformancePage(){
  const {player,career}=usePlayerProfile()
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const [best,setBest]=useState(false)
  const groups=[{title:'combat',items:[['kills',career?.kills??null],['deaths',career?.deaths??null],['assists',null],['adr',null]]},{title:'aim',items:[['accuracy',null],['headshots',null],['opening',null],['clutchRate',null]]},{title:'utility',items:[['utilityDamage',null],['flashes',null],['plants',null],['defuses',null]]},{title:'teamplay',items:[['trades',null],['friendlyFire',null],['spending',null]]}] as const
  const metrics=['headshots','adr','clutchRate','opening','accuracy'] as const
  return <div className="flex min-w-0 flex-col gap-3">
    <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">{groups.map(g=><Card key={g.title} className="border ring-0"><CardHeader><CardTitle>{t(`profile.${g.title}`)}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3">{g.items.map(([key,v])=><div key={key} className="flex items-center justify-between gap-2 text-sm"><span className="text-muted-foreground">{t(`profile.${key}`)}</span><strong className="tabular-nums">{v==null?'—':formatNumber(v,language)}</strong></div>)}</CardContent></Card>)}</div>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('profile.comparison')}</CardTitle><div className="flex flex-wrap gap-2"><Button size="sm" variant={!best?'default':'outline'} onClick={()=>setBest(false)}>{t('profile.average')}</Button><Button size="sm" variant={best?'default':'outline'} onClick={()=>setBest(true)}>{t('profile.best')}</Button></div></CardHeader><CardContent className="grid gap-5 lg:grid-cols-2">{metrics.map(key=>{const max=key==='adr'?120:100;return <div key={key} className="flex flex-col gap-2"><span className="text-sm font-medium">{t(`profile.${key}`)}</span>{[0,1].map((_,i)=><div key={i} className="flex items-center gap-2"><div className="relative h-2 flex-1 overflow-hidden rounded-full bg-muted"><progress max={max} value={0} aria-label={i?t(best?'profile.best':'profile.average'):player.displayName} className={`absolute inset-0 size-full appearance-none [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:rounded-full ${i?'[&::-webkit-progress-value]:bg-muted-foreground [&::-moz-progress-bar]:bg-muted-foreground':'[&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary'}`}/></div><span className="w-12 text-end text-xs tabular-nums">—</span></div>)}</div>})}</CardContent></Card>
  </div>
}
