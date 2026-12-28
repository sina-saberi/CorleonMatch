import { ContentState } from '@/components/organisms/content-state'
import { ScrollableChartContainer } from '@/components/molecules/scrollable-chart-container'
import { ChartNoAxesColumn } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Bar, CartesianGrid, ComposedChart, Line, XAxis, YAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'

import { usePersonalReports, personalPerformance } from './dashboard-report-data'

export function DashboardPerformance() {
  const { t, i18n } = useTranslation()
  const { query, matches } = usePersonalReports()
  const data = personalPerformance(matches)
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
        {query.isPending ? <div role="status" aria-label={t('common.loading')} className="flex h-48 items-end gap-2 px-4 pb-5 md:h-56 xl:h-48 motion-safe:animate-pulse">{[25, 45, 32, 65, 48, 75, 55, 38, 68, 50, 80, 60].map((height, i) => <div key={i} className="flex-1 rounded-t bg-muted" style={{ height: height + '%' }} />)}</div> : !query.isError && <ScrollableChartContainer categoryCount={data.length} config={config} className="h-48 w-full aspect-auto md:h-56 xl:h-48" dir="ltr">
          <ComposedChart accessibilityLayer data={data} margin={{ left: 0, right: 0, top: 8, bottom: 0 }}>
            <CartesianGrid vertical={false} strokeDasharray="3 3" />
            <XAxis dataKey="date" tickLine={false} axisLine={false} tickMargin={8} minTickGap={24} tickFormatter={value => formatDateTime(value, language, 'shortDate').slice(5)} />
            <YAxis width="auto" yAxisId="rate" domain={[0, 100]} tickLine={false} axisLine={false} tickFormatter={value => formatNumber(value / 100, language, { style: 'percent' })} />
            <YAxis width="auto" yAxisId="count" allowDecimals={false} orientation="right" tickLine={false} axisLine={false} tickFormatter={value => formatNumber(value, language)} />
            <ChartTooltip content={<ChartTooltipContent labelFormatter={value => formatDateTime(String(value), language, 'shortDate')} formatter={(value, name) => (
              <div className="flex w-full items-center justify-between gap-3">
                <span className="text-muted-foreground">{name === 'winRate' ? t('dashboard.winRate') : t('dashboard.matchCount')}</span>
                <span className="font-medium tabular-nums">{formatNumber(name === 'winRate' ? Number(value) / 100 : Number(value), language, name === 'winRate' ? { style: 'percent' } : undefined)}</span>
              </div>
            )} />} />
            <Bar maxBarSize={48} yAxisId="count" dataKey="matches" fill="var(--color-matches)" fillOpacity={0.28} radius={[3, 3, 0, 0]} />
            <Line yAxisId="rate" dataKey="winRate" type="monotone" stroke="var(--color-winRate)" strokeWidth={2} dot={{ r: 2, fill: 'var(--color-winRate)' }} activeDot={{ r: 4 }} />
          </ComposedChart>
        </ScrollableChartContainer>}
        {query.isError && (
          <ContentState mode={query.isPending ? 'loading' : 'error'} message={t(query.isPending ? 'common.loading' : 'common.connectionError')} />
        )}
      </CardContent>
    </Card>
  )
}
