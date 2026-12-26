import { ContentState } from '@/components/organisms/content-state'
import { Download, MonitorDown } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { getDownloadLatestAgentReleaseUrl, useGetLatestAgentRelease } from '@/api/generated/agent-releases/agent-releases'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverDescription, PopoverHeader, PopoverTitle, PopoverTrigger } from '@/components/ui/popover'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function AgentDownloadMenu() {
  const { t, i18n } = useTranslation()
  const release = useGetLatestAgentRelease({ query: { refetchInterval: 60_000, retry: false } })
  const latest = release.data?.latest
  return (
    <Popover onOpenChange={open => { if (open) void release.refetch() }}>
      <PopoverTrigger asChild>
        <Button variant="ghost" aria-label={t('agentRelease.download')}>
          <Download aria-hidden="true" className="size-4" />
          <span className="hidden sm:inline">{t('agentRelease.download')}</span>
        </Button>
      </PopoverTrigger>
      <PopoverContent align="end" className="w-80 max-w-[calc(100vw-2rem)] gap-4 p-4">
        <PopoverHeader>
          <PopoverTitle className="flex items-center gap-2 text-base"><MonitorDown className="size-5 text-primary" />{t('agentRelease.agent')}</PopoverTitle>
          <PopoverDescription>{t('agentRelease.description')}</PopoverDescription>
        </PopoverHeader>
        <ul className="list-disc space-y-1 ps-4 text-muted-foreground">
          <li>{t('agentRelease.join')}</li>
          <li>{t('agentRelease.host')}</li>
          <li>{t('agentRelease.portable')}</li>
          <li>{t('agentRelease.updates')}</li>
        </ul>
        <p className="text-xs text-muted-foreground">{t('agentRelease.serverHint', { server: window.location.origin })}</p>
        {release.isPending ? <ContentState mode="loading" message={t('common.loading')} /> : release.isError ? <ContentState mode="error" message={t('agentRelease.unavailable')} /> : latest ? (
          <div className="space-y-2">
            <p className="text-xs text-muted-foreground">{t('agentRelease.releaseInfo', { version: latest.version, size: formatNumber(Number(latest.size) / 1048576, resolveLanguage(i18n.resolvedLanguage), { maximumFractionDigits: 1 }) })}</p>
            <Button asChild className="w-full"><a href={getDownloadLatestAgentReleaseUrl()} download><Download className="size-4" />{t('agentRelease.download')}</a></Button>
          </div>
        ) : <p className="text-muted-foreground">{t('agentRelease.noRelease')}</p>}
      </PopoverContent>
    </Popover>
  )
}
