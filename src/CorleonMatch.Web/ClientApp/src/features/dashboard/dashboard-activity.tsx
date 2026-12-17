// TODO(BACKEND_REPORT): Audit/activity reporting is not exposed by the backend; this panel remains empty until real report data is bound.
import { Megaphone, type LucideIcon } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'

export function DashboardActivity() {
  const { t } = useTranslation()
  const entries: { icon: LucideIcon; message: string; time: string }[] = []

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
