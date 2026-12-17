// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { weaponAssets } from '@/constants/assets'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'


export function PlayerWeaponsPage(){
 const {t,i18n}=useTranslation()
 const language=resolveLanguage(i18n.resolvedLanguage)
 const columns=['weapon','kills','accuracy','headshots'] as const
 type Column=typeof columns[number]
 const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'kills',asc:false})
 // TODO(BACKEND_REPORT): no career weapon statistics endpoint is bound.
 const rows:{id:keyof typeof weaponAssets;name:string;weapon:string;kills:number;accuracy:number;headshots:number}[]=[]
 return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.weaponPerformance')}</CardTitle></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[480px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map((key,i)=><SortableColumnHeader key={key} label={t(`profile.${key}`)} className={i?'text-center':'text-start'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='weapon'}))}/>)}</tr></thead><tbody>{rows.map(w=><tr key={w.id} className="border-b last:border-0"><td className="p-3"><div className="flex items-center gap-3"><img src={weaponAssets[w.id]} alt="" className="h-8 w-20 object-contain opacity-80"/><span dir="ltr">{w.name}</span></div></td><td className="text-center tabular-nums text-primary">{formatNumber(w.kills,language)}</td><td className="text-center tabular-nums">{formatNumber(w.accuracy,language,{style:'percent'})}</td><td className="text-center tabular-nums">{formatNumber(w.headshots,language,{style:'percent'})}</td></tr>)}</tbody></table></CardContent></Card>
}
