import { ChartNoAxesColumn } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Bar, CartesianGrid, ComposedChart, Line, XAxis, YAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from '@/components/ui/chart'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'

const data = [
  { date: '2026-11-07', matches: 4, winRate: 42 },
  { date: '2026-11-10', matches: 6, winRate: 53 },
  { date: '2026-11-13', matches: 5, winRate: 47 },
  { date: '2026-11-16', matches: 8, winRate: 65 },
  { date: '2026-11-19', matches: 6, winRate: 58 },
  { date: '2026-11-22', matches: 7, winRate: 63 },
  { date: '2026-11-25', matches: 9, winRate: 76 },
  { date: '2026-11-28', matches: 7, winRate: 68 },
  { date: '2026-12-01', matches: 10, winRate: 82 },
  { date: '2026-12-06', matches: 8, winRate: 74 },
]

export function DashboardPerformance() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const config = {
    matches: { label: t('dashboard.matchCount'), color: 'var(--muted-foreground)' },
    winRate: { label: t('dashboard.winRate'), color: 'var(--primary)' },
  } satisfies ChartConfig

  return (
    <Card size="sm" className="order-first min-w-0 border ring-0 md:col-span-2 xl:order-none xl:col-span-2 2xl:col-span-1">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.matchPerformance')}<ChartNoAxesColumn className="size-4 shrink-0 text-primary" />
        </CardTitle>
        <div className="flex flex-wrap items-center gap-3 text-xs text-muted-foreground">
          <span className="flex items-center gap-1.5"><span className="size-2 rounded-sm bg-muted-foreground/50" />{t('dashboard.matchCount')}</span>
          <span className="flex items-center gap-1.5"><span className="size-2 rounded-full bg-primary" />{t('dashboard.winRate')}</span>
          <span className="ms-auto">{t('dashboard.last30Days')}</span>
        </div>
      </CardHeader>
      <CardContent>
        <ChartContainer config={config} className="h-48 w-full aspect-auto md:h-56 xl:h-48" dir="ltr">
          <ComposedChart accessibilityLayer data={data} margin={{ left: 0, right: 0, top: 8, bottom: 0 }}>
            <CartesianGrid vertical={false} strokeDasharray="3 3" />
            <XAxis dataKey="date" tickLine={false} axisLine={false} tickMargin={8} minTickGap={24} tickFormatter={value => formatDateTime(value, language, 'shortDate').slice(5)} />
            <YAxis yAxisId="rate" domain={[0, 100]} width={42} tickLine={false} axisLine={false} tickFormatter={value => formatNumber(value / 100, language, { style: 'percent' })} />
            <YAxis yAxisId="count" domain={[0, 12]} orientation="right" width={24} tickLine={false} axisLine={false} tickFormatter={value => formatNumber(value, language)} />
            <ChartTooltip content={<ChartTooltipContent labelFormatter={value => formatDateTime(String(value), language, 'shortDate')} formatter={(value, name) => (
              <div className="flex w-full items-center justify-between gap-3">
                <span className="text-muted-foreground">{name === 'winRate' ? t('dashboard.winRate') : t('dashboard.matchCount')}</span>
                <span className="font-medium tabular-nums">{formatNumber(name === 'winRate' ? Number(value) / 100 : Number(value), language, name === 'winRate' ? { style: 'percent' } : undefined)}</span>
              </div>
            )} />} />
            <Bar maxBarSize={48} yAxisId="count" dataKey="matches" fill="var(--color-matches)" fillOpacity={0.28} radius={[3, 3, 0, 0]} />
            <Line yAxisId="rate" dataKey="winRate" type="monotone" stroke="var(--color-winRate)" strokeWidth={2} dot={{ r: 2, fill: 'var(--color-winRate)' }} activeDot={{ r: 4 }} />
          </ComposedChart>
        </ChartContainer>
      </CardContent>
    </Card>
  )
}