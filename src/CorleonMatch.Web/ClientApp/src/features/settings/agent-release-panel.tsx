import { AgentReleaseSkeleton } from './settings-skeleton'
import { SettingsActionBar } from './settings-action-bar'
import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { Upload, PackageCheck, PackagePlus, LoaderCircle } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import {
  getAgentReleaseUpload, getGetLatestAgentReleaseQueryKey, storeAgentReleaseChunk, useGetLatestAgentRelease,
} from '@/api/generated/agent-releases/agent-releases'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { useResumableUpload } from './use-resumable-upload'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { FileDropzone } from '@/components/ui/file-dropzone'
import { ApiError } from '@/lib/api'

export function AgentReleasePanel() {
  const { t, i18n } = useTranslation()
  const queryClient = useQueryClient()
  const [version, setVersion] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const latest = useGetLatestAgentRelease()
  const { upload, fraction } = useResumableUpload({ progress: getAgentReleaseUpload, store: storeAgentReleaseChunk }, () => {
    void queryClient.invalidateQueries({ queryKey: getGetLatestAgentReleaseQueryKey() })
    setVersion('')
    setFile(null)
  })
  const status = upload.error instanceof ApiError ? upload.error.status : null
  const interrupted = upload.isError && status !== 400 && status !== 409 && status !== 413
  const validVersion = /^\d+\.\d+\.\d+$/.test(version)
  const validFile = file && /\.exe$/i.test(file.name) && file.size > 0 && file.size <= 512 * 1024 * 1024
  const valid = validVersion && validFile
  if (latest.isPending) return <AgentReleaseSkeleton />
  if (latest.isError) return <ContentState mode="error" onRetry={() => void latest.refetch()} />
  return <form className="flex min-w-0 flex-col gap-3" onSubmit={event => {
    event.preventDefault()
    if (valid && file && !upload.isPending) upload.mutate({ file, name: version, chunkBytes: 512 * 1024 })
  }}>
    <SettingsActionBar actions={<>
      {upload.isError && <p role="alert" className="text-sm text-destructive">
        {t(status === 409 ? 'agentRelease.versionConflict' : interrupted ? 'agentRelease.interrupted' : 'agentRelease.uploadFailed')}
      </p>}
      {upload.isSuccess && <p role="status" className="text-sm text-primary">{t('agentRelease.published')}</p>}
      <Button type="submit" disabled={!valid || upload.isPending}>{upload.isPending ? <LoaderCircle className="size-4 animate-spin"/> : <Upload className="size-4"/>}{t(upload.isPending ? 'agentRelease.uploading' : interrupted ? 'agentRelease.resume' : 'agentRelease.publish')}</Button>
    </>}>
      <PackageCheck className="size-7 text-primary"/>
      <div className="flex flex-col gap-1"><span className="text-xs text-muted-foreground">{t('agentRelease.currentLabel')}</span><span className="font-semibold">{latest.data?.latest ? 'v' + latest.data.latest.version : t('agentRelease.noRelease')}</span></div>
    </SettingsActionBar>
    <Card className="border ring-0">
      <CardHeader><CardTitle className="flex items-center gap-2"><PackagePlus className="size-5 text-primary"/>{t('agentRelease.newRelease')}</CardTitle></CardHeader>
      <CardContent className="flex flex-col gap-4">
        <div className="flex max-w-xs flex-col gap-2"><Label htmlFor="agent-version">{t('agentRelease.version')}</Label><Input id="agent-version" placeholder="1.2.0" dir="ltr" value={version} onChange={event => { setVersion(event.target.value); upload.reset() }} required disabled={upload.isPending} aria-invalid={version !== '' && !validVersion}/>
          {version !== '' && !validVersion && <p className="text-sm text-destructive">{t('agentRelease.versionFormat')}</p>}</div>
        <FileDropzone file={file} onChange={value => { setFile(value); upload.reset() }} accept=".exe" disabled={upload.isPending} title={t('agentRelease.dropFile')} hint={t('agentRelease.fileFormat')} browse={t('agentRelease.browse')} remove={t('agentRelease.removeFile')}/>
        {file && !validFile && <p role="alert" className="text-sm text-destructive">{t('agentRelease.fileFormat')}</p>}
        {!upload.isSuccess && <p className="text-sm text-muted-foreground">{t('agentRelease.resumeHint')}</p>}
        {(upload.isPending || interrupted) && (fraction === null ? (
          <p role="status" className="text-sm text-muted-foreground">{t('agentRelease.preparing')}</p>
        ) : <div className="flex items-center gap-2">
          <progress className="min-w-0 flex-1 accent-primary" max={1} value={fraction} aria-label={t('agentRelease.uploading')} />
          <span className="text-sm tabular-nums">{formatNumber(fraction, resolveLanguage(i18n.resolvedLanguage), { style: 'percent' })}</span>
        </div>)}
      </CardContent>
    </Card>
  </form>
}
