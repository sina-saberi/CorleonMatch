// Career attributes and achievements require approved historical report calculations.
import { useTranslation } from 'react-i18next'
import { Trophy, Award, Crosshair, Flame, Shield } from 'lucide-react'
import { LineChart, Line, CartesianGrid, XAxis, YAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from '@/components/ui/chart'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'


export function PlayerOverviewPage(){
  const {career,reportsAvailable}=usePlayerProfile()
  const {t,i18n}=useTranslation()
  const language=resolveLanguage(i18n.resolvedLanguage)


  const history:{match:string;value:number}[]=[]
  const config={value:{label:t('players.rating'),color:'var(--primary)'}} satisfies ChartConfig
  return <div className="grid min-w-0 gap-3 lg:grid-cols-2">
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.attributes')}</CardTitle></CardHeader><CardContent><p className="py-8 text-center text-sm text-muted-foreground">{t('dashboard.dataUnavailable')}</p></CardContent></Card>
    <Card className="border ring-0"><CardHeader><CardTitle>{t('profile.achievements')}</CardTitle></CardHeader><CardContent className="flex flex-col divide-y">{([{key:'cups',icon:Trophy},{key:'mvps',icon:Award},{key:'bestKills',icon:Crosshair},{key:'streak',icon:Flame},{key:'clutchRate',icon:Shield}] as const).map(({key,icon:Icon})=><div key={key} className="flex items-center gap-3 py-3"><Icon className="size-5 text-primary"/><span className="flex-1 text-sm">{t(`profile.${key}`)}</span><strong className="tabular-nums">—</strong></div>)}</CardContent></Card>
    <Card className="min-w-0 border ring-0 lg:col-span-2"><CardHeader><CardTitle>{t('profile.progression')}</CardTitle></CardHeader><CardContent>{history.length?<ChartContainer config={config} className="h-56 w-full aspect-auto" dir="ltr"><LineChart data={history} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3"/><XAxis dataKey="match" axisLine={false} tickLine={false}/><YAxis axisLine={false} tickLine={false} tickFormatter={v=>formatNumber(v,language)}/><ChartTooltip content={<ChartTooltipContent/>}/><Line dataKey="value" stroke="var(--primary)" strokeWidth={2}/></LineChart></ChartContainer>:<p className="py-8 text-center text-sm text-muted-foreground">{t(reportsAvailable&&!career?.matches?'profile.noMatches':'dashboard.dataUnavailable')}</p>}</CardContent></Card>
  </div>
}
