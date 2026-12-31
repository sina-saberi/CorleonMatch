import { ContentState } from '@/components/organisms/content-state'
import { useEffect, useState, type ReactElement } from 'react'
import { Download, MonitorDown, X } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { getDownloadLatestAgentReleaseUrl, useGetLatestAgentRelease } from '@/api/generated/agent-releases/agent-releases'
import { Button } from '@/components/ui/button'
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { BottomSheet } from '@/components/molecules/bottom-sheet'

type AgentDownloadMenuProps = {
  trigger?: ReactElement
  open?: boolean
  onOpenChange?: (open: boolean) => void
  onCloseAutoFocus?: (event: Event) => void
}

export function AgentDownloadMenu({ trigger, open, onOpenChange, onCloseAutoFocus }: AgentDownloadMenuProps = {}) {
  const { t, i18n } = useTranslation()
  const [mobile, setMobile] = useState(() => typeof window !== 'undefined' && !window.matchMedia('(min-width: 64rem)').matches)
  useEffect(() => {
    const desktop = window.matchMedia('(min-width: 64rem)')
    const update = () => setMobile(!desktop.matches)
    update()
    desktop.addEventListener('change', update)
    return () => desktop.removeEventListener('change', update)
  }, [])
  const release = useGetLatestAgentRelease({ query: { refetchInterval: 60_000, retry: false } })
  const { refetch } = release
  useEffect(() => {
    if (open) void refetch()
  }, [open, refetch])
  const latest = release.data?.latest
  const handleOpenChange = (value: boolean) => {
    if (value && open === undefined) void refetch()
    onOpenChange?.(value)
  }
  const downloadTrigger = trigger ?? <Button variant="ghost" aria-label={t('agentRelease.download')}><Download aria-hidden="true" className="size-4" /><span className="hidden sm:inline">{t('agentRelease.download')}</span></Button>
  const content = <div className="grid gap-4">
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
  </div>
  if (mobile) return <BottomSheet title={t('agentRelease.agent')} trigger={downloadTrigger} open={open} onOpenChange={handleOpenChange} onCloseAutoFocus={onCloseAutoFocus}>
    <div dir={i18n.dir()} className="grid gap-4"><p className="text-sm text-muted-foreground">{t('agentRelease.description')}</p>{content}</div>
  </BottomSheet>
  return <Dialog open={open} onOpenChange={handleOpenChange}>
    <DialogTrigger asChild>{downloadTrigger}</DialogTrigger>
    <DialogContent dir={i18n.dir()} showCloseButton={false} className="dark max-h-[85dvh] overflow-y-auto sm:max-w-lg" onCloseAutoFocus={onCloseAutoFocus}>
      <DialogHeader>
        <div className="flex items-center justify-between gap-3">
          <DialogTitle className="flex items-center gap-2"><MonitorDown className="size-5 text-primary" aria-hidden="true" />{t('agentRelease.agent')}</DialogTitle>
          <DialogClose asChild><Button variant="ghost" size="icon" aria-label={t('common.close')} title={t('common.close')}><X /></Button></DialogClose>
        </div>
        <DialogDescription>{t('agentRelease.description')}</DialogDescription>
      </DialogHeader>
      {content}
    </DialogContent>
  </Dialog>
}
