import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { Crosshair } from 'lucide-react'
import { weaponCatalog } from '@/constants/game-catalog'
import { playerWeaponReport } from './player-report-data'
import { compareMetric } from '@/features/reports/report-data'
import { usePlayerProfile } from './player-profile-context'

const columns=['weapon','kills','accuracy','headshots'] as const
type Column=typeof columns[number]

export function PlayerWeaponsPage(){
  const {t,i18n}=useTranslation()
  const {matches,reportsAvailable,reportsError}=usePlayerProfile()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'kills',asc:false})
  const report=playerWeaponReport(matches)
  const rows=(report??[]).map(row=>{const weapon=weaponCatalog.find(w=>w.id===row.id);return {...row,weapon:weapon?.name??row.id,image:weapon?.image}}).sort((a,b)=>compareMetric(a[sort.key],b[sort.key],sort.asc))
  const pct=(value:number|null)=>value==null?'—':formatNumber(value,language,{style:'percent',maximumFractionDigits:1})
  const missing=report==null
  return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.weaponPerformance')}</CardTitle>{report?.length ? <StatisticExplanation label={t('states.help')} explanation={t('reports.weaponAccuracyCoverage', { covered: formatNumber(report[0].covered,language), total: formatNumber(report[0].total,language) })} /> : null}</CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[480px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map((key,i)=><SortableColumnHeader key={key} label={t(`profile.${key}`)} className={i?'text-center':'text-start'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='weapon'}))}/>)}</tr></thead><tbody>{rows.map(w=><tr key={w.id} className="border-b last:border-0"><td className="p-3"><div className="flex items-center gap-3">{w.image?<img src={w.image} alt="" className="h-8 w-20 object-contain opacity-80"/>:<Crosshair className="h-8 w-20 text-muted-foreground"/>}<span dir="ltr">{w.weapon}</span></div></td><td className="text-center tabular-nums text-primary">{formatNumber(w.kills,language)}</td><td className="text-center tabular-nums">{pct(w.accuracy)}</td><td className="text-center tabular-nums">{pct(w.headshots)}</td></tr>)}</tbody></table>{!rows.length&&<ContentState mode={reportsError?'error':!reportsAvailable?'loading':!matches.length?'empty':missing?'error':'empty'} message={t(reportsError?'common.connectionError':!reportsAvailable?'common.loading':!matches.length?'profile.noMatches':missing?'dashboard.dataUnavailable':'profile.noWeaponKills')} />}</CardContent></Card>
}
