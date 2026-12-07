import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { weaponAssets } from '@/constants/assets'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'
import { playerReport } from './player-report-data'

const weapons=[{id:'deagle',name:'Desert Eagle',share:.32},{id:'ak47',name:'AK-47',share:.27},{id:'awp',name:'AWP',share:.18},{id:'m4a1',name:'M4A1',share:.15},{id:'usp',name:'USP',share:.08}] as const
export function PlayerWeaponsPage(){
 const {player}=usePlayerProfile()
 const {t,i18n}=useTranslation()
 const language=resolveLanguage(i18n.resolvedLanguage)
 const r=playerReport(player)
 const columns=['weapon','kills','accuracy','headshots'] as const
 type Column=typeof columns[number]
 const [sort,setSort]=useState<{key:Column;asc:boolean}>({key:'kills',asc:false})
 const rows=weapons.map((w,i)=>({...w,weapon:w.name,kills:Math.round(player.kills*w.share),accuracy:player.matches?Math.max(0,w.id==='awp'?r.accuracy*1.7:r.accuracy-i*2)/100:0,headshots:player.matches?Math.max(0,r.headshots-i*6)/100:0})).sort((a,b)=>{
   const x=a[sort.key],y=b[sort.key]
   return (typeof x==='string'?x.localeCompare(String(y),language):x-Number(y))*(sort.asc?1:-1)
 })
 return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.weaponPerformance')}</CardTitle></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[480px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map((key,i)=><SortableColumnHeader key={key} label={t(`profile.${key}`)} className={i?'text-center':'text-start'} direction={sort.key===key?(sort.asc?'ascending':'descending'):undefined} onSort={()=>setSort(old=>({key,asc:old.key===key?!old.asc:key==='weapon'}))}/>)}</tr></thead><tbody>{rows.map(w=><tr key={w.id} className="border-b last:border-0"><td className="p-3"><div className="flex items-center gap-3"><img src={weaponAssets[w.id]} alt="" className="h-8 w-20 object-contain opacity-80"/><span dir="ltr">{w.name}</span></div></td><td className="text-center tabular-nums text-primary">{formatNumber(w.kills,language)}</td><td className="text-center tabular-nums">{formatNumber(w.accuracy,language,{style:'percent'})}</td><td className="text-center tabular-nums">{formatNumber(w.headshots,language,{style:'percent'})}</td></tr>)}</tbody></table></CardContent></Card>
}
