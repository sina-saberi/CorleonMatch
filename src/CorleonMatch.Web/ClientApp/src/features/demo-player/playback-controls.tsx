import { Maximize, Play, SkipBack, SkipForward, Volume2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'

/** Playback control layout; transport remains disabled until a replay is available. */
export function PlaybackControls() {
  const { t } = useTranslation()

  return <section aria-label={t('demoPlayer.controls')} className="flex shrink-0 flex-col gap-3 rounded-xl border bg-card p-3 sm:p-4">
    <div dir="ltr" className="flex items-center gap-3">
      <span className="text-xs tabular-nums text-muted-foreground">--:--</span>
      <input type="range" min={0} max={100} value={0} disabled aria-label={t('demoPlayer.seek')}
        className="h-2 min-w-0 flex-1 accent-primary disabled:opacity-50" />
      <span className="text-xs tabular-nums text-muted-foreground">--:--</span>
    </div>
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div dir="ltr" className="flex items-center gap-1">
        <Button disabled variant="ghost" size="icon" aria-label={t('demoPlayer.previous')}><SkipBack /></Button>
        <Button disabled size="icon-lg" aria-label={t('demoPlayer.play')}><Play /></Button>
        <Button disabled variant="ghost" size="icon" aria-label={t('demoPlayer.next')}><SkipForward /></Button>
      </div>
      <div className="flex flex-wrap items-center gap-2">
        <Button disabled variant="outline" aria-label={t('demoPlayer.speed')}><bdi>1x</bdi></Button>
        <Volume2 aria-hidden="true" className="size-4 text-muted-foreground" />
        <input type="range" min={0} max={100} value={100} disabled aria-label={t('demoPlayer.volume')}
          className="w-16 accent-primary disabled:opacity-50 sm:w-24" />
        <Button disabled variant="ghost" size="icon" aria-label={t('demoPlayer.fullscreen')}><Maximize /></Button>
      </div>
    </div>
  </section>
}