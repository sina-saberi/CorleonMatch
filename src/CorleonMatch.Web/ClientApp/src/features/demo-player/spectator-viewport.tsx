import type { ReactNode } from 'react'
import { MonitorPlay } from 'lucide-react'
import { useTranslation } from 'react-i18next'

type Props = {
  children?: ReactNode
  overlay?: ReactNode
  onChoose?: () => void
  message?: string
  error?: boolean
  fullscreen?: boolean
}

/** Owns the spectator frame, independently of the eventual replay renderer and HUD. */
export function SpectatorViewport({ children, overlay, onChoose, message, error, fullscreen }: Props) {
  const { t } = useTranslation()

  return <section aria-label={t('demoPlayer.viewport')} className={fullscreen
    ? 'relative isolate w-full overflow-hidden bg-background portrait:aspect-video landscape:h-full'
    : 'relative isolate aspect-video min-h-48 w-full xl:aspect-auto xl:min-h-[240px] xl:flex-1 overflow-hidden rounded-xl border bg-background'}>
    <div className="absolute inset-0 flex items-center justify-center">
      {children ?? <button type="button" onClick={onChoose} aria-label={t('demoPlayer.chooseReplay')}
        className="flex h-full w-full flex-col items-center justify-center gap-3 p-6 text-center text-muted-foreground outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary">
        <MonitorPlay aria-hidden="true" className="size-12 opacity-60 sm:size-16" />
        <p role={error ? 'alert' : 'status'} className="text-sm font-medium">{message ?? t('demoPlayer.empty')}</p>
      </button>}
    </div>
    {overlay && <div className="pointer-events-none absolute inset-0">{overlay}</div>}
  </section>
}
