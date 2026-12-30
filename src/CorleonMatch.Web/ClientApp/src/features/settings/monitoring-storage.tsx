import { useState } from 'react'
import { Database, Trash2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { getListReplayAssetsQueryKey } from '@/api/generated/replay-assets/replay-assets'
import {
  getGetStorageFilesQueryKey, getGetStorageUsageQueryKey,
  useGetStorageFiles, useGetStorageUsage, useRemoveStorageFile,
} from '@/api/generated/monitoring/monitoring'
import type { StorageFile } from '@/api/generated/models'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { ApiError } from '@/lib/api'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { MonitoringDeleteDialog } from './monitoring-delete-dialog'
import { ReplayAssetUpload } from './replay-asset-upload'
import { useStorageSize } from './monitoring-format'

const fileCategories = ['demos', 'evidence', 'uploaded'] as const
const categories = [...fileCategories, 'other'] as const
type Category = typeof fileCategories[number]

export function MonitoringStorage() {
  const { t, i18n } = useTranslation()
  const size = useStorageSize()
  const cache = useQueryClient()
  const [category, setCategory] = useState<Category>('demos')
  const [pages, setPages] = useState<string[]>([])
  const [selected, setSelected] = useState<StorageFile | null>(null)
  const usage = useGetStorageUsage({ query: { staleTime: 30000 } })
  const objectsAvailable = usage.data?.objectsAvailable
  const isObjectCategory = category === 'demos' || category === 'evidence'
  const filesEnabled = !isObjectCategory || objectsAvailable === true
  const files = useGetStorageFiles({ category, after: pages.at(-1) }, { query: { enabled: filesEnabled } })
  const remove = useRemoveStorageFile<ApiError>({ mutation: {
    onSuccess: (_result, { data }) => {
      setSelected(null)
      void cache.invalidateQueries({ queryKey: getGetStorageUsageQueryKey() })
      void cache.invalidateQueries({ queryKey: getGetStorageFilesQueryKey() })
      if (data.category === 'uploaded') void cache.invalidateQueries({ queryKey: getListReplayAssetsQueryKey() })
      else void cache.invalidateQueries({
        predicate: query => typeof query.queryKey[0] === 'string' &&
          query.queryKey[0].startsWith('/api/tournaments/') && query.queryKey[0].endsWith('/replays'),
      })
    },
  } })
  return (
    <Card className="min-w-0 border ring-0">
      <CardHeader><CardTitle className="flex items-center gap-2"><Database className="size-5 text-primary" />{t('monitoring.storage')}</CardTitle></CardHeader>
      <CardContent className="flex min-w-0 flex-col gap-3">
        {usage.isPending && <p role="status" className="text-sm text-muted-foreground">{t('common.loading')}</p>}
        {(usage.isError || objectsAvailable === false) && <div role="alert" className="flex items-center gap-2 text-sm text-muted-foreground">
          {t('monitoring.storageUnavailable')}
          <Button type="button" variant="outline" size="sm" onClick={() => void usage.refetch()}>{t('common.retry')}</Button>
        </div>}
        {usage.data && <div className="flex flex-col gap-3">
          <dl className="grid gap-2 rounded-md border p-3 sm:grid-cols-2">
            {categories.map(value => {
              const item = usage.data.categories.find(row => row.category === value)
              const objectData = value === 'demos' || value === 'evidence' || value === 'other'
              const count = item && (!objectData || objectsAvailable)
                ? formatNumber(Number(item.count), resolveLanguage(i18n.resolvedLanguage))
                : t('monitoring.unavailable')
              return <div key={value} className="min-w-0">
                <dt className="text-xs text-muted-foreground">{t(`monitoring.${value}`)}</dt>
                <dd className="text-sm tabular-nums">{size(objectData && !objectsAvailable ? null : item?.bytes)} · {count}</dd>
              </div>
            })}
            <div><dt className="text-xs text-muted-foreground">{t('monitoring.database')}</dt><dd className="text-sm tabular-nums">{size(usage.data.databaseBytes)}</dd></div>
          </dl>
          <div className="flex flex-wrap gap-1" role="group" aria-label={t('monitoring.files')}>
            {fileCategories.map(value => (
              <Button key={value} type="button" size="sm" variant={value === category ? 'secondary' : 'ghost'}
                aria-pressed={value === category} onClick={() => { setPages([]); setCategory(value) }}>{t(`monitoring.${value}`)}</Button>
            ))}
          </div>
          {category === 'uploaded' && <ReplayAssetUpload />}
          {filesEnabled && files.isPending && <p role="status" className="text-sm text-muted-foreground">{t('common.loading')}</p>}
          {filesEnabled && files.isError && <Button type="button" variant="outline" size="sm" className="self-start" onClick={() => void files.refetch()}>{t('common.retry')}</Button>}
          {filesEnabled && files.data && <>
            {!files.data.files.length && <p className="text-sm text-muted-foreground">{t('monitoring.noFiles')}</p>}
            {files.data.files.length > 0 && <ul aria-label={t('monitoring.files')} className="divide-y rounded-md border">
              {files.data.files.map(file => <li key={file.key} className="flex items-center gap-2 px-3 py-2">
                <div className="min-w-0 flex-1">
                  <p title={file.key} className="truncate text-sm font-medium"><bdi>{file.key}</bdi></p>
                  <p className="text-xs text-muted-foreground">{size(file.bytes)}</p>
                </div>
                <Button type="button" size="icon-sm" variant="ghost"
                  aria-label={t('monitoring.deleteFile', { file: file.key })} onClick={() => { remove.reset(); setSelected(file) }}>
                  <Trash2 className="size-4" />
                </Button>
              </li>)}
            </ul>}
            {(pages.length > 0 || files.data.next) && <div className="flex gap-2">
              <Button type="button" size="sm" variant="outline" disabled={!pages.length} onClick={() => setPages(value => value.slice(0, -1))}>{t('monitoring.previous')}</Button>
              <Button type="button" size="sm" variant="outline" disabled={!files.data.next}
                onClick={() => { const next = files.data?.next; if (next) setPages(value => [...value, next]) }}>{t('monitoring.next')}</Button>
            </div>}
          </>}
        </div>}
        <MonitoringDeleteDialog name={selected?.key ?? null} pending={remove.isPending}
          description={t(category === 'uploaded' ? 'monitoring.deleteAssetHelp' : 'monitoring.deleteReplayHelp')}
          error={remove.isError ? t(remove.error.status === 409 ? 'monitoring.deleteBusy' : 'monitoring.deleteFailed') : undefined}
          onClose={() => setSelected(null)} onDelete={() => selected && remove.mutate({ data: { category, key: selected.key, version: selected.version } })} />
      </CardContent>
    </Card>
  )
}
