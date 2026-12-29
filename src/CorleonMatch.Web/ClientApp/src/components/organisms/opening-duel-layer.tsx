import { Fragment, useEffect, useMemo, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import { divIcon, type Marker as LeafletMarker } from 'leaflet'
import { Marker, Polyline, Tooltip } from 'react-leaflet'
import { useTranslation } from 'react-i18next'
import type { OpeningDuelEvent, OpeningDuelParticipant } from '@/api/generated/models'
import type { TacticalMapContext } from '@/components/organisms/tactical-map'
import { PlayerAvatarImage } from '@/components/molecules/player-avatar-image'
import { cn } from '@/lib/utils'
import { openingDuelKey, openingDuelPoint } from '@/lib/opening-duel-data'

function OpeningDuelMarker({ participant, position, role, active, onSelect }: {
  participant: OpeningDuelParticipant; position: [number, number]; role: 'Killer' | 'Victim'; active: boolean; onSelect: () => void
}) {
  const { t } = useTranslation()
  const marker = useRef<LeafletMarker | null>(null)
  const [content] = useState(() => document.createElement('div'))
  const size = active ? 56 : 40
  const icon = useMemo(() => divIcon({
    html: content,
    className: 'rounded-full bg-transparent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring',
    iconSize: [size, size], iconAnchor: [size / 2, size / 2], tooltipAnchor: [0, -size / 2],
  }), [content, size])
  const label = `${t(role === 'Killer' ? 'tacticalMap.killer' : 'tacticalMap.victim')}: ${participant.name}`
  useEffect(() => {
    // Leaflet's native title is otherwise an immutable creation option.
    const element = marker.current?.getElement()
    if (element) { element.title = label; element.setAttribute('aria-label', label) }
  }, [label, icon])
  return <>
    <Marker ref={marker} position={position} icon={icon} title={label} keyboard riseOnHover
      opacity={1} zIndexOffset={active ? 1000 : 0} eventHandlers={{ click: onSelect }}>
      <Tooltip direction="top">{label}</Tooltip>
    </Marker>
    {createPortal(<PlayerAvatarImage playerId={participant.userId} name={participant.name} className={cn(
      // Leaflet's unlayered marker-image width:auto must not override the photo crop.
      'grid-cols-1 grid-rows-1 border-2 bg-background font-bold text-foreground shadow-md ring-2 [&>img]:size-full!',
      active ? 'size-14 text-lg ring-foreground' : 'size-10 text-base ring-background',
      role === 'Killer' ? 'border-primary' : 'border-dashed border-destructive',
    )}/>, content)}
  </>
}

/** A report layer; the host supplies the sole world-to-map transform. */
export function OpeningDuelLayer({ context, events, selected, onSelect }: {
  context: TacticalMapContext; events: readonly OpeningDuelEvent[]; selected: string; onSelect: (key: string) => void
}) {
  // Paint selected positions last so overlaps retain a clear active duel.
  const ordered = [...events].sort((a, b) => Number(openingDuelKey(a) === selected) - Number(openingDuelKey(b) === selected))
  return <>{ordered.map(event => {
    if (!event.killerPosition || !event.victimPosition) return null
    const killer = context.project(openingDuelPoint(event.killerPosition))
    const victim = context.project(openingDuelPoint(event.victimPosition))
    if (!killer || !victim) return null
    const key = openingDuelKey(event)
    const active = selected === key
    const select = () => onSelect(key)
    return <Fragment key={key}>
      <Polyline positions={[killer, victim]} pathOptions={{ color: 'var(--primary)', weight: active ? 3 : 1, opacity: active ? 0.9 : 0.15 }} eventHandlers={{ click: select }}/>
      <OpeningDuelMarker participant={event.killer} position={killer} role="Killer" active={active} onSelect={select}/>
      <OpeningDuelMarker participant={event.victim} position={victim} role="Victim" active={active} onSelect={select}/>
    </Fragment>
  })}</>
}
