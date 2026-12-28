import { ContentState } from '@/components/organisms/content-state'
import { Megaphone } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from '@/constants/game-catalog'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'

export function DashboardActivity() {
  const { t, i18n } = useTranslation()
  const query = useHistoricalReports()
  const entries = [...(query.data ?? [])].filter(m => !!m.date).reverse().slice(0,5).map(m => ({
    id: m.id, icon: Megaphone, message: t('dashboard.mapRecorded', { tournament: m.tournamentName, map: mapCatalog.find(map => map.id === m.map)?.name ?? m.map }),
    time: formatDateTime(m.date, resolveLanguage(i18n.resolvedLanguage), 'shortDate'),
  }))

  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.recentActivity')}<Megaphone className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col divide-y">
        {query.isPending && Array.from({ length: 5 }, (_, i) => <div key={i} className="flex items-center gap-2 py-2 motion-safe:animate-pulse" aria-hidden="true"><div className="size-4 rounded bg-muted" /><div className="h-3 flex-1 rounded bg-muted" /><div className="h-3 w-12 rounded bg-muted" /></div>)}
        {!query.isPending && (query.isError || !entries.length) && <ContentState mode={query.isPending ? 'loading' : query.isError ? 'error' : 'empty'} message={t(query.isPending ? 'common.loading' : query.isError ? 'common.connectionError' : 'dashboard.noReports')} />}
        {entries.map(({ id, icon: Icon, message, time }) => (
          <div key={id} className="flex min-w-0 items-center gap-2 py-2">
            <Icon className="size-4 shrink-0 text-primary" aria-hidden="true" />
            <p className="min-w-0 flex-1 truncate text-xs leading-relaxed" title={message}>{message}</p>
            <span className="max-w-20 shrink-0 text-end text-xs text-muted-foreground">{time}</span>
          </div>
        ))}
      </CardContent>
    </Card>
  )
}
