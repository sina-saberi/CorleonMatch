import { ScrollableChartContainer } from '@/components/molecules/scrollable-chart-container'
import { useState } from 'react'
import { Coins, Wallet, Target } from 'lucide-react'
import { useOutletContext } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { BarChart, Bar, CartesianGrid, XAxis, YAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { SortableColumnHeader } from '@/components/molecules/sortable-column-header'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { compareMetric, type ReportMatch } from './report-data'
import { economyReport } from './report-economy-data'

const columns = ['player', 'coveredPlayerRounds', 'spending', 'averagePurchase', 'kills', 'costPerKill'] as const
type Column = typeof columns[number]

export function ReportEconomyPage() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const matches = useOutletContext<ReportMatch[]>()
  const report = economyReport(matches)
  const [sort, setSort] = useState<{ key: Column; asc: boolean }>({ key: 'costPerKill', asc: true })
  const n = (value: number | null) => value == null ? '—' : formatNumber(value, language)
  const money = (value: number | null) => value == null ? '—' : formatNumber(value, language, { style: 'currency', currency: 'USD' })
  const config = { spending: { label: t('reports.spending'), color: 'var(--primary)' } } satisfies ChartConfig
  const history = report.matches.map((match, index) => ({ ...match, label: `${n(index + 1)} · ${match.map}` }))
  const rows = [...report.players].sort((a, b) => {
    if (sort.key === 'player') return compareMetric(a.player.name, b.player.name, sort.asc)
    const key = sort.key === 'coveredPlayerRounds' ? 'rounds' : sort.key
    return compareMetric(a[key], b[key], sort.asc)
  })
  const summary = [
    { key: 'totalSpending', icon: Coins, value: report.total.spending },
    { key: 'averagePurchase', icon: Wallet, value: report.total.averagePurchase },
    { key: 'costPerKill', icon: Target, value: report.total.costPerKill },
  ] as const

  if (!report.matches.length) {
    return <Card className="border ring-0"><CardContent className="flex flex-col items-center gap-3 py-12 text-muted-foreground">
      <Coins className="size-9" />
      {t(matches.length ? 'reports.spendingEvidenceUnavailable' : 'reports.noResults')}
    </CardContent></Card>
  }

  return <div className="flex min-w-0 flex-col gap-4">
    <p className="text-sm text-muted-foreground">
      {t('reports.spendingCoverage', { covered: n(report.matches.length), total: n(matches.length) })}
      {report.coveredPlayers < report.totalPlayers && (
        <> {t('reports.spendingPlayerCoverage', { covered: n(report.coveredPlayers), total: n(report.totalPlayers) })}</>
      )}
    </p>
    <div className="grid gap-3 sm:grid-cols-3">
      {summary.map(({ key, icon: Icon, value }) => (
        <Card key={key} className="min-w-0 gap-2 border p-4 ring-0">
          <div className="flex items-center justify-between gap-2">
            <span className="text-sm text-muted-foreground">{t(`reports.${key}`)}</span>
            <Icon className="size-5 shrink-0 text-primary" />
          </div>
          <strong className="text-xl tabular-nums sm:text-2xl">{money(value)}</strong>
        </Card>
      ))}
    </div>
    <Card className="min-w-0 border ring-0">
      <CardHeader><CardTitle>{t('reports.spendingByMatch')}</CardTitle></CardHeader>
      <CardContent>
        <ScrollableChartContainer categoryCount={history.length} config={config} className="h-56 w-full aspect-auto" dir="ltr">
          <BarChart accessibilityLayer data={history}>
            <CartesianGrid vertical={false} strokeDasharray="3 3" />
            <XAxis dataKey="label" tick={{ fontSize: 10 }} axisLine={false} tickLine={false} />
            <YAxis width="auto" tickFormatter={value => money(value)} axisLine={false} tickLine={false} />
            <ChartTooltip content={<ChartTooltipContent
              labelFormatter={(_, payload) => payload[0]?.payload.tournamentName}
              formatter={value => [money(Number(value)), t('reports.spending')]}
            />} />
            <Bar dataKey="spending" fill="var(--color-spending)" radius={[4, 4, 0, 0]} maxBarSize={64} />
          </BarChart>
        </ScrollableChartContainer>
      </CardContent>
    </Card>
    <div className="grid gap-3 lg:grid-cols-2">
      <Card className="border ring-0"><CardHeader><CardTitle>{t('reports.spendingDistribution')}</CardTitle></CardHeader><CardContent className="space-y-3">
        {report.categorizedRounds > 0 ? <>
          <p className="text-xs text-muted-foreground">{t('reports.purchaseCategoryCoverage', { covered: n(report.categorizedRounds), total: n(report.purchaseRounds) })}</p>
          {report.categories.map(category => <div key={category.category} className="flex justify-between gap-3 text-sm"><span>{t(`reports.purchaseCategory.${category.category}`)}</span><strong>{money(category.spending)}</strong></div>)}
        </> : <p className="text-sm text-muted-foreground">{t('reports.purchaseCategoriesUnavailable')}</p>}
        {report.uncategorizedSpending > 0 && <div className="flex justify-between gap-3 text-sm"><span>{t('reports.uncategorizedSpending')}</span><strong>{money(report.uncategorizedSpending)}</strong></div>}
      </CardContent></Card>
      <Card className="border ring-0"><CardHeader><CardTitle>{t('reports.purchaseHabits')}</CardTitle></CardHeader><CardContent className="space-y-3">
        {report.purchaseRounds > 0 ? <>
          <p className="text-xs text-muted-foreground">{t('reports.purchaseBandDefinition')}</p>
          {report.buyTypes.map(buy => <div key={buy.type} className="flex justify-between gap-3 text-sm"><span>{t(`reports.${buy.type}`)} ({n(buy.rounds)})</span><strong>{buy.winRate == null ? '—' : formatNumber(buy.winRate, language, { style: 'percent', maximumFractionDigits: 1 })}</strong></div>)}
        </> : <p className="text-sm text-muted-foreground">{t('reports.spendingEvidenceUnavailable')}</p>}
      </CardContent></Card>
    </div>
    <Card className="min-w-0 border ring-0">
      <CardHeader><CardTitle>{t('reports.economyLeaderboard')}</CardTitle></CardHeader>
      <CardContent className="overflow-x-auto">
        <table className="w-full min-w-[720px] text-sm">
          <thead><tr className="border-b text-muted-foreground">
            {columns.map(key => <SortableColumnHeader key={key} label={t(`reports.${key}`)}
              className={key === 'player' ? 'text-start' : 'text-center'}
              direction={sort.key === key ? (sort.asc ? 'ascending' : 'descending') : undefined}
              onSort={() => setSort(old => ({ key, asc: old.key === key ? !old.asc : key === 'player' || key === 'costPerKill' }))}
            />)}
          </tr></thead>
          <tbody>{rows.map(row => (
            <tr key={row.player.id} className="border-b last:border-0">
              <td className="p-2"><PlayerIdentity name={row.player.name} playerId={row.player.id} avatar={row.player.avatar} /></td>
              <td className="text-center tabular-nums">{n(row.rounds)}</td>
              <td className="text-center tabular-nums">{money(row.spending)}</td>
              <td className="text-center tabular-nums">{money(row.averagePurchase)}</td>
              <td className="text-center tabular-nums">{n(row.kills)}</td>
              <td className="text-center font-medium tabular-nums text-primary">{money(row.costPerKill)}</td>
            </tr>
          ))}</tbody>
        </table>
      </CardContent>
    </Card>
  </div>
}
