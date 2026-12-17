import { Link } from 'react-router-dom'
import { useGetDashboard } from '@/api/generated/dashboard/dashboard'
import { Shield, Swords } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function DashboardRecentMatches() {
  const { t, i18n } = useTranslation()
  const query = useGetDashboard({ query: { refetchInterval: 5000 } })
  const matches = query.data?.recentMatches ?? []
  const language = resolveLanguage(i18n.resolvedLanguage)

  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.recentMatches')}<Swords className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-1 flex-col justify-center gap-2">
        {!matches.length && <p className="text-xs text-muted-foreground" role="status">{t(query.isPending ? 'common.loading' : query.isError ? 'common.connectionError' : 'dashboard.dataUnavailable')}</p>}
        {matches.map(match => {
          const won = Number(match.alpha) > Number(match.bravo)
          return (
            <div key={match.tournamentId + match.map} className="flex min-w-0 items-center gap-2 rounded-lg border bg-background/30 p-2">
              <Shield className="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
              <div className="min-w-0 flex-1">
                <p dir="ltr" className="truncate text-start text-xs font-medium rtl:text-right"><Link to={'/tournaments/' + match.tournamentId + '/matches'}>{t('operations.alpha')} / {t('operations.bravo')}</Link></p>
                <p className="text-xs text-muted-foreground">{match.map}</p>
              </div>
              <span dir="ltr" className="shrink-0 text-xs font-semibold tabular-nums">{formatNumber(Number(match.alpha), language)} - {formatNumber(Number(match.bravo), language)}</span>
              <span className={won ? 'shrink-0 rounded bg-emerald-500/15 px-1.5 py-1 text-xs text-emerald-400' : 'shrink-0 rounded bg-destructive/15 px-1.5 py-1 text-xs text-red-400'}>
                {t(Number(match.alpha) === Number(match.bravo) ? 'matchResults.draw' : won ? 'dashboard.victory' : 'dashboard.defeat')}
              </span>
            </div>
          )
        })}
      </CardContent>
    </Card>
  )
}
