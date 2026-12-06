import { CalendarDays, Trophy } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { assets } from '@/constants/assets'

export function DashboardTournamentCard() {
  const { t } = useTranslation()

  return (
    <Card size="sm" className="relative isolate col-span-2 min-h-28 justify-center gap-2 overflow-hidden border bg-card p-3 shadow-none ring-0 sm:col-span-4 2xl:col-span-2">
      <img src={assets.tournamentBackground} alt="" className="pointer-events-none absolute inset-0 -z-10 h-full w-full object-cover object-[70%_center] opacity-50" />
      <div aria-hidden="true" className="absolute inset-0 -z-10 bg-linear-to-r from-card via-card/90 to-card/30 rtl:bg-linear-to-l" />
      <div className="flex items-center gap-2">
        <Trophy className="size-4 text-primary" aria-hidden="true" />
        <h2 className="rounded-sm bg-primary px-2 py-0.5 text-xs font-semibold text-primary-foreground">{t('dashboard.nextTournament')}</h2>
      </div>
      <p className="text-base font-semibold">{t('dashboard.tournamentUnavailable')}</p>
      <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
        <CalendarDays className="size-3.5 shrink-0" aria-hidden="true" />
        {t('dashboard.scheduleUnavailable')}
      </div>
    </Card>
  )
}