import { ContentState } from '@/components/organisms/content-state'
import { Crown } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { filterMatches, defaultFilters } from '@/features/reports/report-data'
import { ratingLeaderboard } from './dashboard-report-data'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'


export function DashboardLeaderboard() {
  const { t, i18n } = useTranslation()
  const query = useHistoricalReports()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const players = ratingLeaderboard(filterMatches(query.data ?? [], defaultFilters, language === 'fa')).filter(p => p.rank <= 5)
  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.topPlayers')}<Crown className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col divide-y">
        {query.isPending && Array.from({ length: 5 }, (_, i) => <div key={i} aria-hidden="true" className="flex items-center gap-2 py-1 first:pt-0 last:pb-0 motion-safe:animate-pulse"><div className="size-4 rounded bg-muted" /><div className="size-8 rounded-full bg-muted" /><div className="h-3 w-24 rounded bg-muted" /><div className="ms-auto h-3 w-8 rounded bg-muted" /></div>)}
        {!query.isPending && (query.isError || !players.length) ? <ContentState mode={query.isPending ? 'loading' : query.isError ? 'error' : 'empty'} message={t(query.isPending ? 'common.loading' : query.isError ? 'common.connectionError' : 'dashboard.noReports')} /> : null}
        {players.map((player) => (
          <div key={player.player.id} className="flex min-w-0 items-center gap-1 py-1 first:pt-0 last:pb-0">
            <span className="w-5 shrink-0 text-center text-xs font-bold tabular-nums text-primary">{formatNumber(player.rank, language)}</span>
            <PlayerIdentity name={player.name} playerId={player.player.id} className="flex-1 text-xs" trailing={<span className="text-xs tabular-nums text-muted-foreground">{formatNumber(player.rating!, language, { maximumFractionDigits: 2 })}</span>} />
          </div>
        ))}
      </CardContent>
    </Card>
  )
}
