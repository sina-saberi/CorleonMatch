import { Link } from 'react-router-dom'
import { useGetDashboard } from '@/api/generated/dashboard/dashboard'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { CalendarDays, RotateCw, Trophy } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { assets, mapAssets } from '@/constants/assets'

export function DashboardTournamentCard() {
  const { t, i18n } = useTranslation()
  const query = useGetDashboard({ query: { refetchInterval: 5000 } })
  const next = query.data?.nextTournament

  return (
    <Card size="sm" className="relative isolate col-span-2 min-h-28 min-w-0 justify-center gap-2 overflow-hidden border bg-card p-3 shadow-none ring-0 sm:col-span-4 2xl:col-span-2">
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden">
        <img src={mapAssets.dust2} alt="" className="size-full object-cover object-[70%_center] opacity-50" />
        <div className="absolute inset-0 bg-linear-to-r from-card via-card/90 to-card/30 rtl:bg-linear-to-l" />
      </div>
      <div className="flex items-center gap-2">
        <Trophy className="size-4 text-primary" aria-hidden="true" />
        <h2 className="rounded-sm bg-primary px-2 py-0.5 text-xs font-semibold text-primary-foreground">{t('dashboard.nextTournament')}</h2>
      </div>
      {next ? <>
        <p className="min-w-0 break-words text-base font-semibold"><Link to={'/tournaments/' + next.id} className="hover:text-primary focus-visible:underline"><bdi dir="auto">{next.name}</bdi></Link></p>
        <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
          <CalendarDays className="size-3.5 shrink-0" aria-hidden="true" />
          <span>{formatDateTime(`${next.scheduledDate}T${next.scheduledTime}Z`, resolveLanguage(i18n.resolvedLanguage), 'dateTime')}</span>
        </div>
      </> : query.isPending ? <div role="status" aria-label={t('common.loading')} aria-busy="true" className="space-y-2 py-1">
        <div className="h-5 w-3/4 rounded bg-muted motion-safe:animate-pulse" />
        <div className="h-3 w-1/2 rounded bg-muted motion-safe:animate-pulse" />
      </div> : query.isError ? <div role="alert" className="flex min-w-0 items-center justify-between gap-2">
        <p className="text-sm text-muted-foreground">{t('common.connectionError')}</p>
        <Button type="button" variant="ghost" size="icon-sm" aria-label={t('common.retry')} disabled={query.isFetching} onClick={() => void query.refetch()}><RotateCw aria-hidden="true" className={query.isFetching ? 'motion-safe:animate-spin' : undefined} /></Button>
      </div> : <div role="status" className="flex items-center gap-2 py-1 text-muted-foreground">
        <img src={assets.emptyGlock} alt="" className="h-8 w-12 shrink-0 object-contain" />
        <p className="text-sm">{t('dashboard.noUpcomingTournament')}</p>
      </div>}
    </Card>
  )
}
