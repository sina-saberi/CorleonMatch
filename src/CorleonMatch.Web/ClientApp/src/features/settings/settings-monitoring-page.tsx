import { Activity, HardDrive } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useGetSystemMonitoring } from '@/api/generated/monitoring/monitoring'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { MonitoringBackups } from './monitoring-backups'
import { MonitoringStorage } from './monitoring-storage'
import { useStorageSize } from './monitoring-format'

function SystemUsage() {
  const { t, i18n } = useTranslation()
  const size = useStorageSize()
  const query = useGetSystemMonitoring({ query: { refetchInterval: 15000 } })
  const info = query.data
  const days = Number(info?.uptimeSeconds) / 86400
  const uptime = formatNumber(days * (days < 1 ? 24 : 1), resolveLanguage(i18n.resolvedLanguage), { maximumFractionDigits: 1 })
  const ram = info?.memoryUsedBytes == null || info.memoryTotalBytes == null ? null : Number(info.memoryUsedBytes) / Number(info.memoryTotalBytes)
  const disk = info?.diskAvailableBytes == null || info.diskTotalBytes == null ? null : 1 - Number(info.diskAvailableBytes) / Number(info.diskTotalBytes)
  return (
    <Card className="min-w-0 border ring-0">
      <CardHeader><CardTitle className="flex items-center gap-2"><Activity className="size-5 text-primary" />{t('monitoring.system')}</CardTitle></CardHeader>
      <CardContent>
        {query.isPending && <p role="status" className="text-sm text-muted-foreground">{t('common.loading')}</p>}
        {query.isError && <Button variant="outline" onClick={() => void query.refetch()}>{t('common.retry')}</Button>}
        {info && <dl className="grid gap-3 sm:grid-cols-2">
          <div className="flex flex-col gap-1">
            <dt className="text-sm text-muted-foreground">{t(info.memoryScope === 'container' ? 'monitoring.containerRam' : 'monitoring.ram')}</dt>
            <dd className="text-sm font-medium">{size(info.memoryUsedBytes)} / {size(info.memoryTotalBytes)}</dd>
            {ram !== null && <progress className="w-full accent-primary" max={1} value={ram} aria-label={t('monitoring.ram')} />}
          </div>
          <div className="flex flex-col gap-1">
            <dt className="flex items-center gap-1 text-sm text-muted-foreground"><HardDrive className="size-4" />{t('monitoring.disk')}</dt>
            <dd className="text-sm font-medium">{t('monitoring.diskFree', { free: size(info.diskAvailableBytes), total: size(info.diskTotalBytes) })}</dd>
            {disk !== null && <progress className="w-full accent-primary" max={1} value={disk} aria-label={t('monitoring.disk')} />}
          </div>
          <div><dt className="text-sm text-muted-foreground">{t('monitoring.webRam')}</dt><dd className="text-sm font-medium">{size(info.processBytes)}</dd></div>
          <div><dt className="text-sm text-muted-foreground">{t('monitoring.uptime')}</dt><dd className="text-sm font-medium">{t(days < 1 ? 'monitoring.hours' : 'monitoring.days', { value: uptime })}</dd></div>
        </dl>}
      </CardContent>
    </Card>
  )
}

export function SettingsMonitoringPage() {
  return (
    <div className="grid min-w-0 items-start gap-3 lg:grid-cols-2">
      <div className="flex min-w-0 flex-col gap-3">
        <SystemUsage />
        <MonitoringBackups />
      </div>
      <MonitoringStorage />
    </div>
  )
}
