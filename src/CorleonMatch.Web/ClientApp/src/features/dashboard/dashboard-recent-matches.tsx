import { ContentState } from '@/components/organisms/content-state'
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
        {query.isPending && Array.from({ length: 3 }, (_, i) => <div key={i} aria-hidden="true" className="flex items-center gap-2 rounded-lg border bg-background/30 p-2 motion-safe:animate-pulse"><div className="size-5 rounded bg-muted" /><div className="flex flex-1 flex-col gap-1"><div className="h-3 w-20 rounded bg-muted" /><div className="h-3 w-12 rounded bg-muted" /></div><div className="h-3 w-8 rounded bg-muted" /><div className="h-6 w-12 rounded bg-muted" /></div>)}
        {!query.isPending && !matches.length && <ContentState mode={query.isPending ? 'loading' : query.isError ? 'error' : 'error'} message={t(query.isPending ? 'common.loading' : query.isError ? 'common.connectionError' : 'dashboard.dataUnavailable')} />}
        {matches.map(match => {
          const known = match.playerTeam === 'Alpha' || match.playerTeam === 'Bravo'
          const won = match.playerTeam === 'Alpha' ? Number(match.alpha) > Number(match.bravo) : Number(match.bravo) > Number(match.alpha)
          return (
            <div key={match.tournamentMapId} className="flex min-w-0 items-center gap-2 rounded-lg border bg-background/30 p-2">
              <Shield className="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
              <div className="min-w-0 flex-1">
                <p dir="ltr" className="truncate text-start text-xs font-medium rtl:text-right"><Link to={'/tournaments/' + match.tournamentId + '/matches'}>{t('operations.alpha')} / {t('operations.bravo')}</Link></p>
                <p className="text-xs text-muted-foreground">{match.map}</p>
              </div>
              <span dir="ltr" className="shrink-0 text-xs font-semibold tabular-nums">{formatNumber(Number(match.alpha), language)} - {formatNumber(Number(match.bravo), language)}</span>
              <span className={!known ? 'shrink-0 rounded bg-muted px-1.5 py-1 text-xs text-muted-foreground' : won ? 'shrink-0 rounded bg-emerald-500/15 px-1.5 py-1 text-xs text-emerald-400' : 'shrink-0 rounded bg-destructive/15 px-1.5 py-1 text-xs text-red-400'}>
                {t(!known ? 'tournaments.completed' : Number(match.alpha) === Number(match.bravo) ? 'matchResults.draw' : won ? 'dashboard.victory' : 'dashboard.defeat')}
              </span>
            </div>
          )
        })}
      </CardContent>
    </Card>
  )
}
