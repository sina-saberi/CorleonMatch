import { useTranslation } from 'react-i18next'
import { cn } from '@/lib/utils'

export function BotBadge({ className }: { className?: string }) {
  const { t, i18n } = useTranslation()
  return <span dir={i18n.dir()} className={cn('inline-flex min-h-6 shrink-0 items-center justify-center whitespace-nowrap rounded border bg-muted/40 px-1.5 py-0.5 text-xs leading-5 text-muted-foreground', className)}>{t('operations.bot')}</span>
}
