import { ContentState } from '@/components/organisms/content-state'
import { useTranslation } from 'react-i18next'
import { Map } from 'lucide-react'
import { Card, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapReport } from '@/features/reports/report-map-data'
import { mapCatalog } from '@/constants/game-catalog'
import { usePlayerProfile } from './player-profile-context'

export function PlayerMapsPage() {
  const {t,i18n}=useTranslation()
  const {matches,reportsAvailable,reportsError}=usePlayerProfile()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const maps=mapReport(matches)
  if(!maps.length)return <ContentState mode={reportsError ? 'error' : reportsAvailable ? 'empty' : 'loading'} message={t(reportsError?'common.connectionError':reportsAvailable?'profile.noMatches':'common.loading')} />
  const n=(value:number|null|undefined,options?:Intl.NumberFormatOptions)=>value==null?'—':formatNumber(value,language,options)
  return <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">{maps.map(map=>{
    const info=mapCatalog.find(m=>m.id===map.map)
    const career=map.players[0]
    const stats=[{label:'matches',value:n(career.matches)},{label:'winRate',value:n(career.winRate,{style:'percent',maximumFractionDigits:1})},
      {label:'kd',value:n(career.kd,{minimumFractionDigits:2,maximumFractionDigits:2})},{label:'rating',value:n(career.rating,{minimumFractionDigits:2,maximumFractionDigits:2})}] as const
    return <Card key={map.map} className="overflow-hidden border py-0 ring-0"><div className="relative isolate flex h-32 items-end bg-muted p-4">{info?.image?<img src={info.image} alt="" className="absolute inset-0 -z-10 size-full object-cover"/>:<Map className="absolute end-4 top-4 size-20 text-muted-foreground/25"/>}<div className="absolute inset-0 -z-10 bg-linear-to-t from-background to-transparent"/><h2 className="text-xl font-bold">{info?.name??map.map}</h2></div><CardContent className="grid grid-cols-2 gap-3 pb-4 sm:grid-cols-4">{stats.map(s=><div key={s.label}><p className="text-xs text-muted-foreground">{t(`players.${s.label}`)}</p><strong className="text-lg tabular-nums">{s.value}</strong></div>)}</CardContent></Card>
  })}</div>
}
