import { useEffect, useState } from 'react'
import { Bomb, Crosshair, ShieldCheck, Trophy } from 'lucide-react'

export type SpectatorFeedEvent = {
  id: string
  team: 'Alpha' | 'Bravo'
  kind: 'kill' | 'plant' | 'defuse' | 'round'
  player: string
  detail: string
  target?: string
  targetTeam?: 'Alpha' | 'Bravo'
}

const icons = { kill: Crosshair, plant: Bomb, defuse: ShieldCheck, round: Trophy }
const teamText = (team: string) => team === 'Alpha' ? 'text-sky-400' : 'text-primary'

/** Shows recent replay notifications; preview mode keeps sample events visible for design review. */
export function SpectatorEventFeed({ events, preview = false }: { events: SpectatorFeedEvent[], preview?: boolean }) {
  const [visible, setVisible] = useState<SpectatorFeedEvent[]>([])

  useEffect(() => {
    if (preview) return
    const show = window.setTimeout(() => setVisible(events.slice(-3)), 0)
    const hide = window.setTimeout(() => setVisible([]), 4500)
    return () => {
      window.clearTimeout(show)
      window.clearTimeout(hide)
    }
  }, [events, preview])

  return <div aria-live="polite" className="absolute start-3 top-3 flex max-w-[calc(100%-1.5rem)] flex-col items-start gap-1.5">
    {(preview ? events : visible).map(event => {
      const Icon = icons[event.kind]
      return <div key={event.id} className={'flex items-center gap-2 rounded-md border border-current/25 px-3 py-2 text-xs shadow-sm ' + teamText(event.team) + (event.team === 'Alpha' ? ' bg-sky-950/90' : ' bg-background/90')}>
        <Icon className="size-4 shrink-0" />
        <span className="font-semibold">{event.player}</span>
        <span className="text-foreground/80">{event.detail}</span>
        {event.target && <span className={'font-semibold ' + teamText(event.targetTeam ?? event.team)}>{event.target}</span>}
      </div>
    })}
  </div>
}
