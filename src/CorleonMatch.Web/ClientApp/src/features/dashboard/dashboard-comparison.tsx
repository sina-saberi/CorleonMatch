import { ContentState } from '@/components/organisms/content-state'
import { UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { PolarAngleAxis, PolarGrid, Radar, RadarChart, PolarRadiusAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { useSession } from '@/features/auth/auth-queries'
import { filterMatches, defaultFilters } from '@/features/reports/report-data'
import { ratingLeaderboard, skillComparison } from './dashboard-report-data'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function DashboardComparison() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const query = useHistoricalReports()
  const { user } = useSession()
  const matches = query.data ?? []
  const data = skillComparison(matches, user?.id).map(row => ({ ...row, skill: t(`profile.${row.skill}`) }))
  const rating = ratingLeaderboard(matches).find(p => p.player.id === user?.id)?.rating
  const rank = ratingLeaderboard(filterMatches(matches, defaultFilters, language === 'fa')).find(p => p.player.id === user?.id)?.rank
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
        {query.isPending && <div role="status" aria-label={t('common.loading')} className="flex h-44 items-center justify-center motion-safe:animate-pulse"><div className="size-32 rounded-full border-8 border-muted bg-muted/30" /></div>}
        {!query.isPending && (query.isError || !data.length) && <ContentState mode={query.isPending ? 'loading' : query.isError ? 'error' : 'empty'} message={t(query.isPending ? 'common.loading' : query.isError ? 'common.connectionError' : 'dashboard.noReports')} />}
        {!query.isPending && !query.isError && data.length > 0 && <ChartContainer config={config} className="h-44 w-full aspect-auto" dir="ltr">
          <RadarChart data={data} outerRadius="70%" accessibilityLayer>
            <PolarRadiusAxis domain={[0,100]} tick={false} axisLine={false}/><PolarGrid stroke="var(--border)" />
            <PolarAngleAxis dataKey="skill" tick={{ fontSize: 10, fill: 'var(--muted-foreground)' }} />
            <ChartTooltip content={<ChartTooltipContent formatter={(value, name) => (
              <div className="flex w-full justify-between gap-3"><span>{t(name === 'self' ? 'dashboard.you' : 'dashboard.playerAverage')}</span><span className="tabular-nums">{formatNumber(Number(value), language)}</span></div>
            )} />} />
            <Radar dataKey="average" stroke="var(--color-average)" fill="var(--color-average)" fillOpacity={0.12} />
            <Radar dataKey="self" stroke="var(--color-self)" fill="var(--color-self)" fillOpacity={0.25} strokeWidth={2} dot={{ r: 2 }} />
          </RadarChart>
        </ChartContainer>}
        <div className="grid grid-cols-2 gap-2">
          <div className="rounded-lg border bg-background/30 p-2 text-center">
            <p className="text-xs text-muted-foreground">{t('dashboard.overallRating')}</p>
            <p className="text-lg font-bold text-primary tabular-nums">{rating == null ? '—' : formatNumber(rating, language, { maximumFractionDigits: 2 })}</p>
          </div>
          <div className="rounded-lg border bg-background/30 p-2 text-center">
            <p className="text-xs text-muted-foreground">{t('dashboard.monthlyRank')}</p>
            <p className="text-lg font-bold text-primary tabular-nums">{rank == null ? '—' : formatNumber(rank, language)}</p>
          </div>
        </div>
      </CardContent>
    </Card>
  )
}
