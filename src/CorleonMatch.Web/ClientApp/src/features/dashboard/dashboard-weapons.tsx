import { ContentState } from '@/components/organisms/content-state'
import { Star } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { usePersonalReports } from './dashboard-report-data'
import { weaponReport } from '@/features/reports/report-weapon-data'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { Progress } from '@/components/ui/progress'

export function DashboardWeapons() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const { query, matches } = usePersonalReports()
  const weapons = query.isSuccess ? weaponReport(matches).filter(weapon => weapon.kills > 0).slice(0, 5) : []
  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.favoriteWeapons')}<Star className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-1 flex-col justify-between gap-3">
        {weapons.map(weapon => (
          <div key={weapon.name} className="flex min-h-8 flex-1 items-center gap-3">
            <img src={weapon.image} alt="" className="h-8 w-20 shrink-0 object-contain brightness-0 invert" />
            <div className="flex min-w-0 flex-1 flex-col gap-1.5">
              <div className="flex items-center justify-between gap-2 text-xs">
                <span dir="ltr" className="font-medium">{weapon.name}</span>
                <span className="tabular-nums text-muted-foreground">{weapon.killShare==null?'—':formatNumber(weapon.killShare,language,{style:'percent',maximumFractionDigits:1})}</span>
              </div>
              {weapon.killShare==null?<div className="h-1 w-full rounded-full bg-muted" aria-label={t('dashboard.dataUnavailable')}/>:<Progress value={weapon.killShare*100} dir="ltr" aria-label={weapon.name} className="rtl:-scale-x-100" />}
            </div>
          </div>
        ))}
        {query.isPending && Array.from({ length: 5 }, (_, i) => <div key={i} aria-hidden="true" className="flex min-h-8 flex-1 items-center gap-3 motion-safe:animate-pulse"><div className="h-6 w-20 shrink-0 rounded bg-muted" /><div className="flex flex-1 flex-col gap-1.5"><div className="flex justify-between"><div className="h-3 w-16 rounded bg-muted" /><div className="h-3 w-8 rounded bg-muted" /></div><div className="h-1 rounded-full bg-muted" /></div></div>)}
        {!query.isPending && (query.isError || !weapons.length) && (
          <ContentState mode={query.isPending ? 'loading' : query.isError ? 'error' : 'empty'} message={t(query.isPending ? 'common.loading' : query.isError ? 'common.connectionError' : 'dashboard.noReports')} />
        )}
      </CardContent>
    </Card>
  )
}
