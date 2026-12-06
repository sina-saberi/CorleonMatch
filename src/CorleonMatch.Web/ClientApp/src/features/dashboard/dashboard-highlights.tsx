import { Crosshair, Crown, Flame, Zap } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function DashboardHighlights() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const records = [
    { label: t('dashboard.mostKills'), icon: Crosshair, value: formatNumber(32, language) },
    { label: t('dashboard.bestClutch'), icon: Crown, value: t('dashboard.clutchValue', { one: formatNumber(1, language), four: formatNumber(4, language) }) },
    { label: t('dashboard.longestStreak'), icon: Zap, value: formatNumber(7, language) },
  ]

  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.monthlyHighlights')}<Flame className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="grid flex-1 grid-cols-3 content-center gap-2">
        {records.map(({ label, icon: Icon, value }) => (
          <div key={label} className="flex min-w-0 flex-col items-center justify-center gap-3 rounded-lg border bg-background/30 px-1 py-4 text-center">
            <Icon className="size-7 text-primary" aria-hidden="true" />
            <span className="text-lg font-bold tabular-nums">{value}</span>
            <span className="text-xs text-muted-foreground">{label}</span>
          </div>
        ))}
      </CardContent>
    </Card>
  )
}
