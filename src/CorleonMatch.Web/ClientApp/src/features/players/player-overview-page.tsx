// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { useTranslation } from 'react-i18next'
import { Trophy, Award, Crosshair, Flame, Shield } from 'lucide-react'
import { RadarChart, Radar, PolarGrid, PolarAngleAxis, PolarRadiusAxis, LineChart, Line, CartesianGrid, XAxis, YAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from '@/components/ui/chart'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'
import { playerReport } from './player-report-data'

export function PlayerOverviewPage(){
  const {player}=usePlayerProfile()
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)
  const report=playerReport(player)
  const skills=['aim','firepower','utility','support','survival','clutch'] as const
  const data=skills.map(key=>({skill:t(`profile.${key}`),value:report[key]}))
  const history:{match:string;value:number}[]=[]
  const config={value:{label:t('players.rating'),color:'var(--primary)'}} satisfies ChartConfig
  return <div className="grid min-w-0 gap-3 lg:grid-cols-2">
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.attributes')}</CardTitle></CardHeader><CardContent><ChartContainer config={config} className="h-64 w-full aspect-auto" dir="ltr"><RadarChart data={data} accessibilityLayer outerRadius="70%"><PolarGrid stroke="var(--border)"/><PolarAngleAxis dataKey="skill" tick={{fontSize:11,fill:'var(--muted-foreground)'}}/><PolarRadiusAxis domain={[0,100]} tick={false} axisLine={false}/><ChartTooltip content={<ChartTooltipContent/>}/><Radar dataKey="value" fill="var(--primary)" stroke="var(--primary)" fillOpacity={.2} strokeWidth={2}/></RadarChart></ChartContainer></CardContent></Card>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('profile.achievements')}</CardTitle></CardHeader><CardContent className="flex flex-col divide-y">{([{key:'cups',icon:Trophy},{key:'mvps',icon:Award},{key:'bestKills',icon:Crosshair},{key:'streak',icon:Flame},{key:'clutchRate',icon:Shield}] as const).map(({key,icon:Icon})=><div key={key} className="flex items-center gap-3 py-3"><Icon className="size-5 text-primary"/><span className="flex-1 text-sm">{t(`profile.${key}`)}</span><strong className="tabular-nums">{formatNumber(key==='clutchRate'?report[key]/100:report[key],language,key==='clutchRate'?{style:'percent'}:undefined)}</strong></div>)}</CardContent></Card>
    <Card className="min-w-0 border ring-0 lg:col-span-2"><CardHeader><CardTitle>{t('profile.progression')}</CardTitle></CardHeader><CardContent>{history.length?<ChartContainer config={config} className="h-56 w-full aspect-auto" dir="ltr"><LineChart data={history} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="match" axisLine={false} tickLine={false}/><YAxis axisLine={false} tickLine={false} tickFormatter={v=>formatNumber(v,language)}/><ChartTooltip content={<ChartTooltipContent/>}/><Line dataKey="value" stroke="var(--primary)" strokeWidth={2}/></LineChart></ChartContainer>:<p className="py-8 text-center text-sm text-muted-foreground">{t('profile.noMatches')}</p>}</CardContent></Card>
  </div>
}
