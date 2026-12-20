import type { LucideIcon } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { Progress } from '@/components/ui/progress'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

type DashboardStatCardProps = {
  label: string
  icon: LucideIcon
  value: number | null
  percentage?: boolean
  progress?: number
  status?: string
}

export function DashboardStatCard({ label, icon: Icon, value, percentage, progress, status }: DashboardStatCardProps) {
  const { i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)

  return (
    <Card size="sm" className="min-w-0 justify-between gap-3 border shadow-none ring-0">
      <div className="flex items-center justify-between gap-2 px-3">
        <h2 className="text-xs font-medium text-muted-foreground">{label}</h2>
        <Icon className="size-5 shrink-0 text-primary" aria-hidden="true" />
      </div>
      <div className="flex flex-col gap-2 px-3">
        <span className="text-2xl font-bold leading-none tabular-nums">
          {value === null ? '\u2014' : formatNumber(value, language, percentage ? { style: 'percent' } : undefined)}
        </span>
        {(status || (value !== null && progress !== undefined)) && <div className="flex items-center gap-2">
          {status && <span role="status" className="text-xs text-muted-foreground">{status}</span>}
          {value !== null && progress !== undefined && <Progress value={progress} dir="ltr" aria-label={label} className="min-w-4 flex-1 rtl:-scale-x-100" />}
        </div>}
      </div>
    </Card>
  )
}
