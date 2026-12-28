import { Camera, Crosshair, Eye, Maximize, Pause, PersonStanding, Play, SkipBack, SkipForward, Volume2 } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { clock } from './engine/playback'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { Mode } from './engine/camera'

type Props = {
  autoSwitch?: boolean
  onAutoSwitch?: () => void
  playlist?: ReactNode
  duration?: number
  time?: number
  playing?: boolean
  speed?: number
  disabled?: boolean
  previousDisabled?: boolean
  nextDisabled?: boolean
  onSeek?: (time: number) => void
  onToggle?: () => void
  onPrevious?: () => void
  onNext?: () => void
  onSpeed?: () => void
  onFullscreen?: () => void
  cameraMode?: Mode
  onCameraMode?: (mode: 'Eyes' | 'Chase') => void
}

export function PlaybackControls({ autoSwitch = true, onAutoSwitch, playlist, duration, time = 0, playing = false, speed = 1, disabled = true,
  previousDisabled = true, nextDisabled = true, onSeek, onToggle, onPrevious, onNext, onSpeed, onFullscreen, cameraMode = 'Eyes', onCameraMode }: Props) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const CameraIcon = cameraMode === 'Eyes' ? Eye : cameraMode === 'Chase' ? PersonStanding : Camera
  const cameraLabel = t(cameraMode === 'Eyes' ? 'demoPlayer.firstPerson' : cameraMode === 'Chase' ? 'demoPlayer.thirdPerson' : 'demoPlayer.freeCamera')
  const timeLabel = (value: number) => clock(value).split(':').map(part => formatNumber(Number(part), language, { minimumIntegerDigits: 2, useGrouping: false })).join(':')

  return <section aria-label={t('demoPlayer.controls')} className="flex shrink-0 flex-col gap-3 rounded-xl border bg-card p-3 sm:p-4">
    <div dir="ltr" className="flex items-center gap-3">
      <span className="text-xs tabular-nums text-muted-foreground">{duration === undefined ? '--:--' : timeLabel(time)}</span>
      <input type="range" min={0} max={duration ?? 100} step="any" value={time} disabled={disabled} onChange={event => onSeek?.(event.target.valueAsNumber)} aria-label={t('demoPlayer.seek')}
        className="h-2 min-w-0 flex-1 accent-primary disabled:opacity-50" />
      <span className="text-xs tabular-nums text-muted-foreground">{duration === undefined ? '--:--' : timeLabel(duration)}</span>
    </div>
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div dir="ltr" className="flex items-center gap-1">
        <Button disabled={disabled || previousDisabled} onClick={onPrevious} variant="ghost" size="icon" aria-label={t('demoPlayer.previous')}><SkipBack /></Button>
        <Button disabled={disabled} onClick={onToggle} size="icon-lg" aria-label={t(playing ? 'demoPlayer.pause' : 'demoPlayer.play')}>{playing ? <Pause /> : <Play />}</Button>
        <Button disabled={disabled || nextDisabled} onClick={onNext} variant="ghost" size="icon" aria-label={t('demoPlayer.next')}><SkipForward /></Button>
      </div>
      <div className="flex flex-wrap items-center gap-2">
        <Button disabled={disabled} onClick={onSpeed} variant="outline" aria-label={t('demoPlayer.speed')}><bdi>{formatNumber(speed, language)}x</bdi></Button>
        {playlist}
        <Button disabled={disabled || !onAutoSwitch} variant={autoSwitch ? 'default' : 'outline'} size="icon"
          aria-pressed={autoSwitch} aria-label={t('demoPlayer.autoSwitch')} title={t('demoPlayer.autoSwitch')} onClick={onAutoSwitch}>
          <Crosshair aria-hidden="true" />
        </Button>
        <Button disabled={disabled || !onCameraMode} variant="outline" size="icon" aria-label={cameraLabel} title={cameraLabel}
          onClick={() => onCameraMode?.(cameraMode === 'Eyes' ? 'Chase' : 'Eyes')}><CameraIcon aria-hidden="true" /></Button>
        <Volume2 aria-hidden="true" className="size-4 text-muted-foreground" />
        <input type="range" min={0} max={100} value={100} disabled aria-label={t('demoPlayer.volume')}
          className="w-16 accent-primary disabled:opacity-50 sm:w-24" />
        <Button disabled={disabled} onClick={onFullscreen} variant="ghost" size="icon" aria-label={t('demoPlayer.fullscreen')}><Maximize /></Button>
      </div>
    </div>
  </section>
}
