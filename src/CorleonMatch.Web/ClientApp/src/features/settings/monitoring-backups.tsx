import { useState } from 'react'
import { Archive, Download, Trash2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import {
  getDownloadMonitoringBackupUrl, getGetMonitoringBackupsQueryKey,
  useGetMonitoringBackups, useRemoveMonitoringBackup, useRequestMonitoringBackup,
} from '@/api/generated/backups/backups'
import type { BackupEntry } from '@/api/generated/models'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { ApiError } from '@/lib/api'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { MonitoringDeleteDialog } from './monitoring-delete-dialog'
import { useStorageSize } from './monitoring-format'

export function MonitoringBackups() {
  const { t, i18n } = useTranslation()
  const size = useStorageSize()
  const cache = useQueryClient()
  const key = getGetMonitoringBackupsQueryKey()
  const [selected, setSelected] = useState<BackupEntry | null>(null)
  const query = useGetMonitoringBackups({ query: { refetchInterval: result => result.state.data?.busy ? 2000 : 15000 } })
  const create = useRequestMonitoringBackup<ApiError>({ mutation: {
    onSuccess: catalog => cache.setQueryData(key, catalog),
    onError: () => { void cache.invalidateQueries({ queryKey: key }) },
  } })
  const remove = useRemoveMonitoringBackup({ mutation: {
    onSuccess: () => {
      setSelected(null)
      void cache.invalidateQueries({ queryKey: key })
    },
  } })
  const date = (day: string, time: string) => formatDateTime(`${day}T${time}Z`, resolveLanguage(i18n.resolvedLanguage), 'dateTime')
  const catalog = query.data
  return (
    <Card className="min-w-0 border ring-0">
      <CardHeader>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <CardTitle className="flex items-center gap-2"><Archive className="size-5 text-primary" />{t('monitoring.backups')}</CardTitle>
          <Button type="button" size="sm" disabled={!catalog || catalog.busy || create.isPending} onClick={() => create.mutate()}>
            {t('monitoring.backupNow')}
          </Button>
        </div>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {query.isPending && <p role="status" className="text-sm text-muted-foreground">{t('common.loading')}</p>}
        {query.isError && <Button variant="outline" className="self-start" onClick={() => void query.refetch()}>{t('common.retry')}</Button>}
        {catalog && <>
          <div className="space-y-1 text-sm text-muted-foreground">
            <p>{t(catalog.automatic ? 'monitoring.schedule' : 'monitoring.scheduleOff')}</p>
            {catalog.nextDate && catalog.nextTime && <p>{t('monitoring.nextBackup', { date: date(catalog.nextDate, catalog.nextTime) })}</p>}
          </div>
          {catalog.busy && <p role="status" className="text-sm text-primary">{t('monitoring.backupRunning')}</p>}
          {(catalog.failed || (create.isError && create.error.status !== 409)) &&
            <p role="alert" className="text-sm text-destructive">{t('monitoring.backupFailed')}</p>}
          {catalog.files.length === 0 && <p className="text-sm text-muted-foreground">{t('monitoring.noBackups')}</p>}
          {catalog.files.length > 0 && <ul aria-label={t('monitoring.backups')} className="divide-y rounded-md border">
            {catalog.files.map(file => {
              const created = date(file.createdDate, file.createdTime)
              return <li key={file.id} className="flex flex-wrap items-center justify-between gap-2 px-3 py-2">
                <div><p className="text-sm font-medium">{created}</p><p className="text-xs text-muted-foreground">{size(file.bytes)}</p></div>
                <div className="flex gap-1">
                  <Button asChild size="sm" variant="outline"><a href={getDownloadMonitoringBackupUrl(file.id)}>
                    <Download className="size-4" aria-hidden="true" />{t('monitoring.download')}
                  </a></Button>
                  <Button type="button" size="icon-sm" variant="ghost" aria-label={t('monitoring.deleteBackup', { date: created })}
                    onClick={() => { remove.reset(); setSelected(file) }}><Trash2 className="size-4" /></Button>
                </div>
              </li>
            })}
          </ul>}
        </>}
        <MonitoringDeleteDialog name={selected && date(selected.createdDate, selected.createdTime)}
          description={t('monitoring.deleteBackupHelp')} pending={remove.isPending}
          error={remove.isError ? t('monitoring.deleteFailed') : undefined}
          onClose={() => setSelected(null)} onDelete={() => selected && remove.mutate({ id: selected.id })} />
      </CardContent>
    </Card>
  )
}
