import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { assetDownloadPercent, type World } from './engine/assets'
import { hitImpact, Spectator, type Mode, type MouseCapture } from './engine/camera'
import { disposePreparedWorld, prepare } from './engine/glb'
import type { Playback } from './engine/playback'
import { sample, type Match } from './engine/replay'
import { AutoSpectator } from './engine/auto-spectator'
import { Stage } from './engine/scene'
import { ReplayAssetProgress } from './replay-asset-progress'

type Props = {
  match: Match
  world: World
  playback: Playback
  selected: number
  autoSwitch: boolean
  cameraMode: Mode
  onTime: (time: number) => void
  onReady: (ready: boolean) => void
  onSelectPlayer: (id: number) => void
}

export default function ReplayCanvas({ match, world, playback, selected, cameraMode, autoSwitch, onTime, onReady, onSelectPlayer }: Props) {
  const { t } = useTranslation()
  const canvas = useRef<HTMLCanvasElement>(null)
  const view = useRef({ selected, cameraMode, autoSwitch, onTime, onReady, onSelectPlayer })
  const [mouseCapture, setMouseCapture] = useState<MouseCapture>('idle')
  const [state, setState] = useState<'loading' | 'ready' | 'error'>('loading')
  const [assetProgress, setAssetProgress] = useState(assetDownloadPercent)
  useEffect(() => { view.current = { selected, cameraMode, autoSwitch, onTime, onReady, onSelectPlayer } }, [selected, cameraMode, autoSwitch, onTime, onReady, onSelectPlayer])

  useEffect(() => {
    const element = canvas.current!
    let cancelled = false
    let frame = 0
    let stage: Stage | undefined
    let spectator: Spectator | undefined
    let resize: ResizeObserver | undefined
    view.current.onReady(false)
    const stop = () => {
      cancelAnimationFrame(frame)
      resize?.disconnect()
      spectator?.dispose()
      stage?.dispose()
      stage = undefined
    }
    prepare(world, match.info, fraction => {
      if (!cancelled) setAssetProgress(Math.floor(assetDownloadPercent + fraction * (100 - assetDownloadPercent)))
    }).then(prepared => {
      if (cancelled) { disposePreparedWorld(prepared); return }
      let ownedByStage = false
      try {
        stage = new Stage(element)
        stage.setWorld(prepared)
        ownedByStage = true
        spectator = new Spectator(element, setMouseCapture)
        resize = new ResizeObserver(() => {
          const width = element.clientWidth, height = element.clientHeight
          if (!width || !height || !stage || !spectator) return
          stage.renderer.setSize(width, height, false)
          spectator.camera.aspect = width / height
          spectator.camera.updateProjectionMatrix()
        })
        resize.observe(element)
        const auto = new AutoSpectator()
        let previous = performance.now(), lastHud = 0
        function render(now: number) {
          if (cancelled || !stage || !spectator) return
          const seconds = Math.min(0.1, (now - previous) / 1000)
          previous = now
          playback.advance(seconds)
          try {
            const poses = sample(match, playback.time)
            const target = auto.update(poses, view.current.selected, playback.time, view.current.autoSwitch, playback.revision, playback.selectionRevision)
            if (target !== view.current.selected) {
              view.current.selected = target
              view.current.onSelectPlayer(target)
            }
            const subject = poses.get(view.current.selected)
            const mode = view.current.selected < 0 ? 'Free' : view.current.cameraMode
            spectator.update(mode, subject, seconds, view.current.selected,
              mode === 'Eyes' ? hitImpact(match, view.current.selected, playback.time) : undefined)
            stage.draw(spectator.camera, poses, view.current.selected, mode, playback.time, match)
            if (now - lastHud >= 65) {
              view.current.onTime(playback.time)
              lastHud = now
            }
            frame = requestAnimationFrame(render)
          } catch {
            playback.playing = false
            view.current.onReady(false)
            setState('error')
            stop()
          }
        }
        frame = requestAnimationFrame(render)
        setState('ready')
        view.current.onReady(true)
      } catch {
        stop()
        if (!ownedByStage) disposePreparedWorld(prepared)
        setState('error')
      }
    }).catch(() => { if (!cancelled) setState('error') })
    return () => {
      cancelled = true
      playback.playing = false
      view.current.onReady(false)
      stop()
    }
  }, [match, world, playback])

  return <>
    <canvas ref={canvas} tabIndex={0} aria-label={t('demoPlayer.viewport')} title={t('demoPlayer.canvasHelp')}
      className={'h-full w-full outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary ' + (cameraMode === 'Eyes' ? 'touch-auto' : 'touch-none')}
      onKeyDown={event => {
        if (event.ctrlKey || event.metaKey || event.altKey) return
        if (event.code === 'Space') {
          event.preventDefault()
          if (!event.repeat && state === 'ready') playback.toggle()
        }
        if (event.code === 'ArrowLeft' || event.code === 'ArrowRight') {
          event.preventDefault()
          playback.seek(playback.time + (event.code === 'ArrowLeft' ? -5 : 5))
        }
        view.current.onTime(playback.time)
      }} />
    {state === 'loading' && <ReplayAssetProgress value={assetProgress} />}
    {state === 'error' && <p role="alert"
      className="absolute inset-0 flex items-center justify-center bg-background p-6 text-center text-sm text-muted-foreground">
      {t('demoPlayer.renderFailed')}
    </p>}
    {state === 'ready' && cameraMode === 'Chase' && <p role="status"
      className={'pointer-events-none absolute bottom-3 start-3 rounded-md bg-background/80 px-2 py-1 text-xs ' + (mouseCapture === 'dragging' ? 'text-primary' : 'text-muted-foreground')}>
      {t('demoPlayer.dragCamera')}
    </p>}
  </>
}
