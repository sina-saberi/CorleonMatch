import { UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { PolarAngleAxis, PolarGrid, Radar, RadarChart } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from '@/components/ui/chart'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function DashboardComparison() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const data = [
    { skill: t('dashboard.aim'), self: 85, average: 65 },
    { skill: t('dashboard.recoil'), self: 72, average: 60 },
    { skill: t('dashboard.awareness'), self: 80, average: 62 },
    { skill: t('dashboard.teamwork'), self: 90, average: 70 },
    { skill: t('dashboard.survival'), self: 68, average: 56 },
  ]
  const config = {
    self: { label: t('dashboard.you'), color: 'var(--primary)' },
    average: { label: t('dashboard.playerAverage'), color: 'var(--muted-foreground)' },
  } satisfies ChartConfig

  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.skillComparison')}<UsersRound className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-1 flex-col gap-2">
        <div className="flex flex-wrap items-center gap-3 text-xs text-muted-foreground">
          <span className="flex items-center gap-1.5"><span className="size-2 rounded-full bg-primary" />{t('dashboard.you')}</span>
          <span className="flex items-center gap-1.5"><span className="size-2 rounded-full bg-muted-foreground" />{t('dashboard.playerAverage')}</span>
        </div>
        <ChartContainer config={config} className="h-44 w-full aspect-auto" dir="ltr">
          <RadarChart data={data} outerRadius="70%" accessibilityLayer>
            <PolarGrid stroke="var(--border)" />
            <PolarAngleAxis dataKey="skill" tick={{ fontSize: 10, fill: 'var(--muted-foreground)' }} />
            <ChartTooltip content={<ChartTooltipContent formatter={(value, name) => (
              <div className="flex w-full justify-between gap-3"><span>{t(name === 'self' ? 'dashboard.you' : 'dashboard.playerAverage')}</span><span className="tabular-nums">{formatNumber(Number(value), language)}</span></div>
            )} />} />
            <Radar dataKey="average" stroke="var(--color-average)" fill="var(--color-average)" fillOpacity={0.12} />
            <Radar dataKey="self" stroke="var(--color-self)" fill="var(--color-self)" fillOpacity={0.25} strokeWidth={2} dot={{ r: 2 }} />
          </RadarChart>
        </ChartContainer>
        <div className="grid grid-cols-2 gap-2">
          <div className="rounded-lg border bg-background/30 p-2 text-center">
            <p className="text-xs text-muted-foreground">{t('dashboard.overallRating')}</p>
            <p className="text-lg font-bold text-primary tabular-nums">{formatNumber(1.86, language, { minimumFractionDigits: 2 })}</p>
          </div>
          <div className="rounded-lg border bg-background/30 p-2 text-center">
            <p className="text-xs text-muted-foreground">{t('dashboard.monthlyRank')}</p>
            <p className="text-lg font-bold text-primary tabular-nums">#{formatNumber(1, language)}</p>
          </div>
        </div>
      </CardContent>
    </Card>
  )
}
