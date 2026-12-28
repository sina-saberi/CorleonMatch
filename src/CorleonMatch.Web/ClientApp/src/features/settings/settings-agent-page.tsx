import { AgentReleaseSkeleton } from './settings-skeleton'
import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { Upload } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { getGetLatestAgentReleaseQueryKey, useGetLatestAgentRelease, usePublishAgentRelease } from '@/api/generated/agent-releases/agent-releases'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ApiError } from '@/lib/api'

export function SettingsAgentPage() {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const [version, setVersion] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [inputKey, setInputKey] = useState(0)
  const latest = useGetLatestAgentRelease()
  const upload = usePublishAgentRelease<ApiError>({ mutation: {
    onSuccess: release => {
      queryClient.setQueryData(getGetLatestAgentReleaseQueryKey(), { latest: release })
      void queryClient.invalidateQueries({ queryKey: getGetLatestAgentReleaseQueryKey() })
      setVersion('')
      setFile(null)
      setInputKey(key => key + 1)
    },
  } })
  const validVersion = /^\d+\.\d+\.\d+$/.test(version)
  const validFile = file && /\.exe$/i.test(file.name) && file.size > 0 && file.size <= 512 * 1024 * 1024
  const valid = validVersion && validFile
  return (
    <Card>
      <CardHeader><CardTitle>{t('agentRelease.manage')}</CardTitle></CardHeader>
      <CardContent className="space-y-5">
        <p className="text-sm text-muted-foreground">{t('agentRelease.adminDescription')}</p>
        {latest.isPending ? <AgentReleaseSkeleton /> : latest.isError ? <ContentState mode="error" onRetry={() => void latest.refetch()} /> : latest.data?.latest ? <p className="rounded-lg border bg-muted/25 p-3 text-sm">{t('agentRelease.current', { version: latest.data.latest.version })}</p> : <ContentState message={t('agentRelease.noRelease')} />}

        <form className="max-w-lg space-y-4" onSubmit={event => {
          event.preventDefault()
          if (valid && file && !upload.isPending) upload.mutate({ data: { version, file } })
        }}>
          <div className="space-y-2"><Label htmlFor="agent-version">{t('agentRelease.version')}</Label><Input id="agent-version" placeholder="1.2.0" dir="ltr" value={version} onChange={event => setVersion(event.target.value)} required disabled={upload.isPending} aria-invalid={version !== '' && !validVersion} />
            {version !== '' && !validVersion && <p className="text-sm text-destructive">{t('agentRelease.versionFormat')}</p>}</div>
          <div className="space-y-2"><Label htmlFor="agent-exe">{t('agentRelease.file')}</Label><Input key={inputKey} id="agent-exe" type="file" accept=".exe" onChange={event => setFile(event.target.files?.[0] ?? null)} required disabled={upload.isPending} aria-invalid={file !== null && !validFile} />
            {file && !validFile && <p className="text-sm text-destructive">{t('agentRelease.fileFormat')}</p>}</div>
          <Button type="submit" disabled={!valid || upload.isPending}><Upload className="size-4" />{t(upload.isPending ? 'agentRelease.uploading' : 'agentRelease.publish')}</Button>
          {upload.isError && <p role="alert" className="text-sm text-destructive">{t(upload.error.status === 409 ? 'agentRelease.versionConflict' : 'agentRelease.uploadFailed')}</p>}
          {upload.isSuccess && <p role="status" className="text-sm text-primary">{t('agentRelease.published')}</p>}
        </form>
      </CardContent>
    </Card>
  )
}
