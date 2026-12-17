// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { useTranslation } from 'react-i18next'
import { Map } from 'lucide-react'
import { Card, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'

const maps:{name:string;image?:string}[]=[]
export function PlayerMapsPage(){
 const {player}=usePlayerProfile()
 const {t,i18n}=useTranslation()
 const language=resolveLanguage(i18n.resolvedLanguage)
 return <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">{maps.map((m,i)=>{const matches=Math.floor(player.matches/3)+(i<player.matches%3?1:0);const wins=Math.floor(player.wins/3)+(i<player.wins%3?1:0);return <Card key={m.name} className="overflow-hidden border py-0 ring-0"><div className="relative isolate flex h-32 items-end bg-muted p-4">{m.image?<img src={m.image} alt="" className="absolute inset-0 -z-10 size-full object-cover"/>:<Map className="absolute end-4 top-4 size-20 text-muted-foreground/25"/>}<div className="absolute inset-0 -z-10 bg-linear-to-t from-background to-transparent"/><h2 className="text-xl font-bold">{m.name}</h2></div><CardContent className="grid grid-cols-3 gap-2 pb-4">{[{label:'matches',value:formatNumber(matches,language)},{label:'winRate',value:formatNumber(matches?wins/matches:0,language,{style:'percent'})},{label:'kd',value:formatNumber(player.deaths?player.kills/player.deaths:0,language,{maximumFractionDigits:2})}].map(s=><div key={s.label}><p className="text-xs text-muted-foreground">{t(`players.${s.label as 'matches'|'winRate'|'kd'}`)}</p><strong className="text-lg tabular-nums">{s.value}</strong></div>)}</CardContent></Card>})}</div>
}
