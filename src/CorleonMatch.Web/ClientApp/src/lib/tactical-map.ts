import type { TacticalMapMetadata } from '@/constants/tactical-maps'

export interface WorldPoint { x: number; y: number; z: number }
export interface MapPoint { x: number; y: number; elevation: number; inside: boolean }

/** Source world XY -> image pixels. Z remains elevation; floors must be explicitly calibrated. */
export function worldToMap(map: TacticalMapMetadata, point: WorldPoint): MapPoint | null {
  if (![point.x, point.y, point.z, map.worldUnitsPerPixel].every(Number.isFinite) || map.worldUnitsPerPixel <= 0) return null
  const x = (point.x - map.origin.x) / map.worldUnitsPerPixel
  const y = (map.origin.y - point.y) / map.worldUnitsPerPixel
  const angle = map.rotation * Math.PI / 180
  const dx = x - map.width / 2, dy = y - map.height / 2
  const px = map.width / 2 + dx * Math.cos(angle) - dy * Math.sin(angle)
  const py = map.height / 2 + dx * Math.sin(angle) + dy * Math.cos(angle)
  return { x: px, y: py, elevation: point.z, inside: px >= 0 && py >= 0 && px <= map.width && py <= map.height }
}

/** Leaflet CRS.Simple uses [northing, easting], with north up rather than raster Y down. */
export function worldToMapLatLng(map: TacticalMapMetadata, point: WorldPoint): [number, number] | null {
  const pixel = worldToMap(map, point)
  return pixel?.inside ? [map.height - pixel.y, pixel.x] : null
}

export type TacticalMapDataState = 'loading' | 'unavailable' | 'empty' | 'ready'
export type TacticalMapState = TacticalMapDataState | 'noMap' | 'unsupported' | 'assetUnavailable' | 'assetFailed'

export function tacticalMapState(mapId: string | undefined, metadata: TacticalMapMetadata | undefined,
  dataState: TacticalMapDataState, asset: 'loading' | 'loaded' | 'failed'): TacticalMapState {
  if (!mapId) return 'noMap'
  if (!metadata?.calibrated) return 'unsupported'
  if (!metadata.image) return 'assetUnavailable'
  if (asset === 'failed') return 'assetFailed'
  if (asset === 'loading' || dataState === 'loading') return 'loading'
  return dataState
}
