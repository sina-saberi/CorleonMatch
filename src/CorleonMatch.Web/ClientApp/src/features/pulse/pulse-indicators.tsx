import { Globe, Send } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { cn } from '@/lib/utils'
import type { PulsePreview, PulseStatus } from './pulse-preview-store'

export function PulseStatusBadge({ status }: { status: PulseStatus }) {
  const { t } = useTranslation()
  return <span className={cn('inline-flex shrink-0 whitespace-nowrap rounded-md border px-2 py-1 text-xs font-medium', status === 'live' ? 'border-primary/30 bg-primary/10 text-primary' : 'border-border bg-muted/40 text-muted-foreground')}>
    {t(`pulse.${status}`)}
  </span>
}

export function PulseChannels({ item }: { item: Pick<PulsePreview, 'website' | 'telegram'> }) {
  const { t } = useTranslation()
  return <span className="inline-flex items-center gap-2 text-muted-foreground">
    {item.website && <span title={t('pulse.website')}><Globe className="size-4" aria-hidden="true" /><span className="sr-only">{t('pulse.website')}</span></span>}
    {item.telegram && <span title={t('pulse.telegram')}><Send className="size-4" aria-hidden="true" /><span className="sr-only">{t('pulse.telegram')}</span></span>}
  </span>
}
