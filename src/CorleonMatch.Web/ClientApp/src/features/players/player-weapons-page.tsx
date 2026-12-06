import { useTranslation } from 'react-i18next'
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
 return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.weaponPerformance')}</CardTitle></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[480px] text-sm"><thead><tr className="border-b text-muted-foreground">{(['weapon','kills','accuracy','headshots'] as const).map((key,i)=><th key={key} className={i?'p-2 text-center':'p-2 text-start'}>{t(`profile.${key}`)}</th>)}</tr></thead><tbody>{weapons.map((w,i)=><tr key={w.id} className="border-b last:border-0"><td className="p-3"><div className="flex items-center gap-3"><img src={weaponAssets[w.id]} alt="" className="h-8 w-20 object-contain opacity-80"/><span dir="ltr">{w.name}</span></div></td><td className="text-center tabular-nums text-primary">{formatNumber(Math.round(player.kills*w.share),language)}</td><td className="text-center tabular-nums">{formatNumber(player.matches?(w.id==='awp'?r.accuracy*1.7:r.accuracy-i*2)/100:0,language,{style:'percent'})}</td><td className="text-center tabular-nums">{formatNumber(player.matches?Math.max(0,r.headshots-i*6)/100:0,language,{style:'percent'})}</td></tr>)}</tbody></table></CardContent></Card>
}
