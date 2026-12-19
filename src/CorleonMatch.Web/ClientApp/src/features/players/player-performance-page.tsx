import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'
import { playerSpending } from './player-report-data'

export function PlayerPerformancePage(){
  const {player,career,careerPlayers,matches,reportsAvailable,reportsError}=usePlayerProfile()
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const [best,setBest]=useState(false)
  const unavailable = reportsError ? t('common.connectionError') : !reportsAvailable ? t('common.loading') : t('profile.statUnavailable')
  const openingUnavailable = reportsAvailable && career?.openingKills === 0 && career.openingDeaths === 0
    ? t('profile.noOpeningDuels')
    : unavailable
  const clutchUnavailable = reportsAvailable && career?.clutchAttempts === 0
    ? t('profile.noClutchAttempts')
    : unavailable
  const withMapCoverage = (value: string, covered: number) => t('profile.recordedMapCount', {
    value,
    covered: formatNumber(covered, language),
    total: formatNumber(matches.length, language),
  })
  const recordedCount = (key: 'bombDefuses' | 'friendlyFireDamage' | 'tradeKills' | 'flashThrows') => {
    const values = matches.flatMap(match => match.players.map(entry => entry[key]))
      .filter((value): value is number => value != null)
    if (!reportsAvailable || values.length === 0 || values.length === matches.length) return unavailable
    const count = values.reduce((total, value) => total + value, 0)
    return withMapCoverage(formatNumber(count, language), values.length)
  }
  const spending = playerSpending(matches, player.id)
  const spendingUnavailable = reportsAvailable && spending.average != null
    ? withMapCoverage(formatNumber(spending.average, language, { style: 'currency', currency: 'USD' }), spending.coveredMaps)
    : unavailable
  const groups=[
    {title:'combat',items:[['kills',career?.kills],['deaths',career?.deaths],['assists',career?.assists],['adr',career?.adr]]},
    {title:'aim',items:[['accuracy',career?.accuracy],['headshots',career?.headshots],['opening',career?.opening,openingUnavailable],['clutchRate',career?.clutchRate,clutchUnavailable]]},
    {title:'utility',items:[['utilityDamage',career?.utilityDamage],['flashes',career?.flashThrows,recordedCount('flashThrows')],['plants',career?.plants],['defuses',career?.bombDefuses,recordedCount('bombDefuses')]]},
    {title:'teamplay',items:[['trades',career?.tradeKills,recordedCount('tradeKills')],['friendlyFire',career?.friendlyFireDamage,recordedCount('friendlyFireDamage')],['spendingPerRound',spending.coveredMaps === matches.length ? spending.average : null,spendingUnavailable]]},
  ] as const
  const metrics=['headshots','adr','clutchRate','opening','accuracy'] as const
  const percentages=new Set<string>(['accuracy','headshots','opening','clutchRate'])
  const missingEvidence = {
    openingEvidenceMissing: new Map<string, string>(),
    accuracyEvidenceMissing: new Map<string, string>(),
  }
  for (const match of matches) {
    if (match.players.some(entry => entry.openingKills == null || entry.openingDeaths == null)) {
      missingEvidence.openingEvidenceMissing.set(match.tournament, match.tournamentName)
    }
    if (match.players.some(entry => entry.shots == null || entry.hits == null)) {
      missingEvidence.accuracyEvidenceMissing.set(match.tournament, match.tournamentName)
    }
  }
  const currentUnavailable = { opening: openingUnavailable, clutchRate: clutchUnavailable, headshots: unavailable, adr: unavailable, accuracy: unavailable }
  const display=(key:string,value:number|null|undefined,empty:string=unavailable)=>value==null?empty:formatNumber(value,language,percentages.has(key)?{style:'percent',maximumFractionDigits:1}:key==='spendingPerRound'?{style:'currency',currency:'USD'}:{maximumFractionDigits:key==='adr'?1:0})
  return <div className="flex min-w-0 flex-col gap-3">
    <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">{groups.map(g=><Card key={g.title} className="border ring-0"><CardHeader><CardTitle>{t(`profile.${g.title}`)}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3">{g.items.map(([key,value,empty])=><div key={key} className="flex items-center justify-between gap-2 text-sm"><span className="text-muted-foreground">{t(`profile.${key}`)}</span><strong className="text-end tabular-nums">{display(key,value,empty)}</strong></div>)}
      {g.title === 'aim' && reportsAvailable && (['openingEvidenceMissing', 'accuracyEvidenceMissing'] as const).map(key => missingEvidence[key].size > 0 && (
        <div key={key} className="border-t pt-3 text-xs text-muted-foreground">
          <p>{t(`profile.${key}`)}</p>
          <ul className="mt-1 space-y-1">
            {[...missingEvidence[key]].map(([id, name]) => (
              <li key={id}><Link className="underline hover:text-primary" to={`/tournaments/${id}/matches`}>{name}</Link></li>
            ))}
          </ul>
        </div>
      ))}
    </CardContent></Card>)}</div>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('profile.comparison')}</CardTitle><div className="flex flex-wrap gap-2"><Button size="sm" variant={!best?'default':'outline'} onClick={()=>setBest(false)}>{t('profile.average')}</Button><Button size="sm" variant={best?'default':'outline'} onClick={()=>setBest(true)}>{t('profile.best')}</Button></div></CardHeader><CardContent className="grid gap-5 lg:grid-cols-2">{metrics.map(key=>{
      const current=career?.[key]??null
      const values = careerPlayers
        .map(player => player[key])
        .filter((value): value is number => value != null)
      const compare=values.length?(best?Math.max(...values):values.reduce((sum,v)=>sum+v,0)/values.length):null
      const max=percentages.has(key)?1:Math.max(120,current??0,compare??0)
      return <div key={key} className="flex flex-col gap-2"><span className="text-sm font-medium">{t(`profile.${key}`)}</span>{[current,compare].map((value,index)=><div key={index} className="flex items-center gap-2"><div className="relative h-2 flex-1 overflow-hidden rounded-full bg-muted">{value!=null&&<progress max={max} value={value} aria-label={index?t(best?'profile.best':'profile.average'):player.displayName} className={`absolute inset-0 size-full appearance-none [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:rounded-full ${index?'[&::-webkit-progress-value]:bg-muted-foreground [&::-moz-progress-bar]:bg-muted-foreground':'[&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary'}`}/>}</div><span className="min-w-16 text-end text-xs tabular-nums">{display(key,value,index === 0 ? currentUnavailable[key] : unavailable)}</span></div>)}</div>
    })}</CardContent></Card>
  </div>
}
