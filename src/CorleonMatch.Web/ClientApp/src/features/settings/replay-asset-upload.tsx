import { useRef, useState } from 'react'
import { Upload } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useListReplayAssets } from '@/api/generated/replay-assets/replay-assets'
import { Button } from '@/components/ui/button'
import { ApiError } from '@/lib/api'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { useReplayAssetUpload } from './use-replay-asset-upload'
import { useStorageSize } from './monitoring-format'

export function ReplayAssetUpload() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const catalog = useListReplayAssets()
  const { upload, fraction } = useReplayAssetUpload()
  const [file, setFile] = useState<File | null>(null)
  const input = useRef<HTMLInputElement>(null)
  const name = file?.name.slice(0, -4).toLowerCase() ?? ''
  const maxBytes = Number(catalog.data?.maxBytes)
  const chunkBytes = Number(catalog.data?.chunkBytes)
  const valid = file !== null && /\.glb$/i.test(file.name) && /^[a-z0-9_-]{1,128}$/.test(name) &&
    !/^(?:con|prn|aux|nul|(?:com|lpt)[0-9])$/.test(name) && file.size >= 24 && file.size <= maxBytes
  const replaces = catalog.data?.assets.some(asset => asset.name.toLowerCase() === name)
  const size = useStorageSize()
  const invalidAsset = upload.error instanceof ApiError && (upload.error.status === 400 || upload.error.status === 413)

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <Button type="button" size="sm" variant="outline" className="self-start" disabled={!catalog.data || upload.isPending}
        onClick={() => input.current?.click()}>
        <Upload className="size-4" aria-hidden="true" />{t('replayAssets.choose')}
      </Button>
      <input ref={input} type="file" accept=".glb" className="hidden" onChange={event => {
        const selected = event.target.files?.[0]
        if (selected) {
          setFile(selected)
          upload.reset()
        }
        event.target.value = ''
      }} />
      {catalog.isPending && <p role="status" className="text-sm text-muted-foreground">{t('common.loading')}</p>}
      {catalog.isError && <div role="alert" className="flex flex-wrap items-center gap-2 text-sm text-destructive">
        {t('common.connectionError')}
        <Button variant="outline" size="sm" onClick={() => void catalog.refetch()}>{t('common.retry')}</Button>
      </div>}
      {file && <div className="flex flex-col gap-2 border-t pt-3">
        <p className="wrap-anywhere text-sm font-medium"><bdi>{file.name}</bdi></p>
        {!valid && <p role="alert" className="text-sm text-destructive">{t('replayAssets.format', { limit: size(maxBytes) })}</p>}
        {upload.isPending && (fraction === null ? (
          <p role="status" className="text-sm text-muted-foreground">{t('replayAssets.preparing')}</p>
        ) : <div className="flex items-center gap-2">
          <progress className="min-w-0 flex-1 accent-primary" max={1} value={fraction} aria-label={t('replayAssets.progress')} />
          <span className="text-sm tabular-nums">{formatNumber(fraction, language, { style: 'percent' })}</span>
        </div>)}
        {upload.isError && <p role="alert" className="text-sm text-destructive">
          {t(invalidAsset ? 'replayAssets.invalid' : 'replayAssets.interrupted')}
        </p>}
        {upload.isSuccess ? (
          <p role="status" className="text-sm text-primary">{t('replayAssets.uploaded')}</p>
        ) : <Button type="button" size="sm" className="self-start" disabled={!valid || upload.isPending || invalidAsset}
          onClick={() => upload.mutate({ file, name, chunkBytes })}>
          {t(upload.isError && !invalidAsset ? 'replayAssets.resume' : replaces ? 'replayAssets.replace' : 'replayAssets.upload')}
        </Button>}
      </div>}
    </div>
  )
}
