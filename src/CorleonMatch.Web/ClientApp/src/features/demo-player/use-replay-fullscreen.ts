import { useEffect, useRef, useState } from 'react'

export function useReplayFullscreen() {
  const frame = useRef<HTMLDivElement>(null)
  const [mode, setMode] = useState<'inline' | 'native' | 'expanded'>('inline')
  const [idle, setIdle] = useState(false)
  const fullscreen = mode !== 'inline'

  async function toggleFullscreen() {
    const element = frame.current
    if (!element) return
    if (mode === 'expanded') {
      setMode('inline')
      return
    }
    if (document.fullscreenElement === element) {
      await document.exitFullscreen().catch(() => setMode('inline'))
      return
    }
    // Some mobile browsers only support native fullscreen for video elements.
    if (!document.fullscreenEnabled || !element.requestFullscreen) {
      setMode('expanded')
      return
    }
    await element.requestFullscreen().catch(() => setMode('expanded'))
  }

  useEffect(() => {
    function syncFullscreen() {
      setMode(document.fullscreenElement === frame.current ? 'native' : 'inline')
    }
    document.addEventListener('fullscreenchange', syncFullscreen)
    return () => document.removeEventListener('fullscreenchange', syncFullscreen)
  }, [])

  useEffect(() => {
    const element = frame.current
    if (!fullscreen || !element) return
    let timer: number
    function reveal() {
      setIdle(false)
      window.clearTimeout(timer)
      timer = window.setTimeout(() => {
        // A held slider or open playlist can go quiet while still in use.
        if (!element?.querySelector('input:active, [role="menu"]')) setIdle(true)
      }, 2000)
    }
    function keyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && mode === 'expanded' && !event.defaultPrevented) setMode('inline')
      reveal()
    }

    element.querySelector('canvas')?.focus({ preventScroll: true })
    reveal()
    const interactions = ['pointermove', 'pointerdown', 'pointerup', 'pointercancel', 'click', 'wheel', 'focusin', 'resize']
    for (const event of interactions) window.addEventListener(event, reveal, true)
    document.addEventListener('keydown', keyDown)
    return () => {
      window.clearTimeout(timer)
      for (const event of interactions) window.removeEventListener(event, reveal, true)
      document.removeEventListener('keydown', keyDown)
    }
  }, [fullscreen, mode])

  return { frame, fullscreen, controlsHidden: fullscreen && idle, toggleFullscreen }
}
