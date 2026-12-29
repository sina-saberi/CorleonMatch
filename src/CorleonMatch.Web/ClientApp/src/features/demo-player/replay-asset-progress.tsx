import { useTranslation } from 'react-i18next'
import { Progress } from '@/components/ui/progress'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function ReplayAssetProgress({ value }: { value: number }) {
  const { t, i18n } = useTranslation()
  const label = t('demoPlayer.loadingAssets')
  const percent = formatNumber(value / 100, resolveLanguage(i18n.resolvedLanguage), { style: 'percent' })

  return (
    <div className="absolute inset-0 flex items-center justify-center bg-background p-6">
      <div className="w-full max-w-xs space-y-3">
        <div className="flex items-center justify-between gap-3 text-sm text-muted-foreground">
          <p role="status">{label}</p>
          <span aria-hidden="true" className="tabular-nums">{percent}</span>
        </div>
        <Progress value={value} dir="ltr" aria-label={label} aria-valuenow={value} aria-valuetext={percent}
          className="h-2 rtl:-scale-x-100" />
      </div>
    </div>
  )
}
