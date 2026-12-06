import { FileText, Megaphone, Trophy, UserPlus, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function DashboardActivity() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const entries = [
    { icon: UsersRound, message: t('dashboard.activityRegistered', { team: 'DustBoyz', cup: 'Corleon Cup #4' }), time: t('dashboard.minutesAgo', { value: formatNumber(33, language) }) },
    { icon: Trophy, message: t('dashboard.activityResult', { alpha: 'Alpha', nova: 'Nova', score: formatNumber(16, language) + ' - ' + formatNumber(12, language) }), time: t('dashboard.hoursAgo', { value: formatNumber(1, language) }) },
    { icon: UserPlus, message: t('dashboard.activityJoined', { name: 'Morteza' }), time: t('dashboard.hoursAgo', { value: formatNumber(3, language) }) },
    { icon: FileText, message: t('dashboard.activityRules'), time: t('dashboard.hoursAgo', { value: formatNumber(5, language) }) },
  ]

  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.recentActivity')}<Megaphone className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col divide-y">
        {entries.map(({ icon: Icon, message, time }) => (
          <div key={message} className="flex min-w-0 items-center gap-2 py-2">
            <Icon className="size-4 shrink-0 text-primary" aria-hidden="true" />
            <p className="min-w-0 flex-1 truncate text-xs leading-relaxed" title={message}>{message}</p>
            <span className="max-w-20 shrink-0 text-end text-xs text-muted-foreground">{time}</span>
          </div>
        ))}
      </CardContent>
    </Card>
  )
}
