import type { ReactNode } from 'react'
import { MonitorPlay } from 'lucide-react'
import { useTranslation } from 'react-i18next'

type Props = {
  children?: ReactNode
  overlay?: ReactNode
}

/** Owns the spectator frame, independently of the eventual replay renderer and HUD. */
export function SpectatorViewport({ children, overlay }: Props) {
  const { t } = useTranslation()

  return <section aria-label={t('demoPlayer.viewport')} className="relative isolate aspect-video min-h-48 w-full xl:aspect-auto xl:min-h-[240px] xl:flex-1 overflow-hidden rounded-xl border bg-background">
    <div className="absolute inset-0 flex items-center justify-center">
      {children ?? <div role="status" className="flex flex-col items-center gap-3 p-6 text-center text-muted-foreground">
        <MonitorPlay aria-hidden="true" className="size-12 opacity-60 sm:size-16" />
        <p className="text-sm font-medium">{t('demoPlayer.empty')}</p>
      </div>}
    </div>
    {overlay && <div className="pointer-events-none absolute inset-0">{overlay}</div>}
  </section>
}