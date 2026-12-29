import type { OpeningDuelEvent, WorldPosition } from '@/api/generated/models'
import type { WorldPoint } from '@/lib/tactical-map'

export const openingDuelKey = (event: OpeningDuelEvent) => `${event.tournamentMapId}:${event.roundSequence}`
export const openingDuelPoint = (point: WorldPosition): WorldPoint => ({ x: Number(point.x), y: Number(point.y), z: Number(point.z) })
