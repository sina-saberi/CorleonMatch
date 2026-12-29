import { Crosshair, ShieldCheck, Trophy } from 'lucide-react'
import { killfeedAssets } from '@/constants/assets'
import { useTranslation } from 'react-i18next'
import { ReplayWeapon } from './replay-weapon'
import { ReplayBombCountdown } from './replay-objective-hud'
import type { ReplayObjectiveState } from './engine/bomb-state'

export type SpectatorFeedEvent = {
  id: string
  team: 'Alpha' | 'Bravo' | 'unknown'
  kind: 'kill' | 'plant' | 'defuse' | 'round'
  player: string
  detail: string
  weapon?: string
  headshot?: boolean
  target?: string
  targetTeam?: 'Alpha' | 'Bravo' | 'unknown'
}

const icons = { kill: Crosshair, plant: ShieldCheck, defuse: ShieldCheck, round: Trophy }
const teamText = (team: string) => team === 'Alpha' ? 'text-sky-400' : team === 'Bravo' ? 'text-primary' : 'text-foreground'

/** Visibility follows demo time, including pauses and backwards seeks. */
export function SpectatorEventFeed({ events, objective }: { events: SpectatorFeedEvent[]; objective?: ReplayObjectiveState }) {
  const { t } = useTranslation()
  return <div aria-live="polite" className="absolute start-3 top-3 flex max-w-[calc(100%-1.5rem)] flex-col items-start gap-1.5">
    {objective && <ReplayBombCountdown state={objective} />}
    {events.map(event => {
      if (objective && event.kind === 'plant') return null
      const headshot = event.kind === 'kill' && event.headshot
      const Icon = icons[event.kind]
      return <div key={event.id} className={'flex w-max max-w-full flex-wrap items-center gap-2 rounded-md border border-current/25 px-3 py-2 text-xs shadow-sm ' + teamText(event.team) + (event.team === 'Alpha' ? ' bg-sky-950/90' : ' bg-background/90')}>
        {event.kind === 'plant' ? <ReplayWeapon weapon="c4" /> : headshot ? <img src={killfeedAssets.headshot} alt={t('demoPlayer.headshot')} className="size-4 shrink-0 object-contain brightness-0 invert" /> : <Icon className="size-4 shrink-0" aria-hidden="true" />}
        <span className="max-w-full break-words font-semibold">{event.player}</span>
        {event.weapon ? <ReplayWeapon weapon={event.weapon} /> : <span className="text-foreground/80">{event.detail}</span>}
        {event.target && <span className={'max-w-full break-words font-semibold ' + teamText(event.targetTeam ?? event.team)}>{event.target}</span>}
      </div>
    })}
  </div>
}
