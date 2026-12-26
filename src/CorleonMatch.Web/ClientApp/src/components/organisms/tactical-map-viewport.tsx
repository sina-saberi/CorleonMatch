import { Suspense, useEffect, useMemo, type ReactNode } from 'react'
import { CRS, type LatLngBoundsExpression } from 'leaflet'
import { ImageOverlay, MapContainer, useMap } from 'react-leaflet'
import 'leaflet/dist/leaflet.css'
import type { TacticalMapMetadata } from '@/constants/tactical-maps'
import { observeTacticalMapViewport } from '@/lib/tactical-map-viewport'

function Viewport({ bounds, label }: { bounds: LatLngBoundsExpression; label: string }) {
  const map = useMap()
  useEffect(() => {
    // MapContainer forwards map options rather than arbitrary HTML attributes.
    map.getContainer().setAttribute('aria-label', label)
    map.getContainer().setAttribute('role', 'region')
  }, [map, label])
  useEffect(() => observeTacticalMapViewport(map, bounds), [map, bounds])
  return null
}

/** Lazy browser-only Leaflet surface; the generic host owns shared states and asset checks. */
export default function TacticalMapViewport({ metadata, label, onAssetError, children }: {
  metadata: TacticalMapMetadata; label: string; onAssetError: () => void; children?: ReactNode
}) {
  const bounds = useMemo<LatLngBoundsExpression>(() => [[0, 0], [metadata.height, metadata.width]], [metadata])
  return <MapContainer crs={CRS.Simple} bounds={bounds} minZoom={-5} maxZoom={3} zoomSnap={0}
    zoomControl={false} attributionControl={false} scrollWheelZoom touchZoom
    className="h-80 w-full bg-background! md:aspect-square md:h-auto">
    <Viewport bounds={bounds} label={label}/>
    {metadata.image && <ImageOverlay url={metadata.image} bounds={bounds} eventHandlers={{ error: onAssetError }}/>}
    {/* A lazy visualization must not suspend and dispose the map that hosts it. */}
    <Suspense fallback={null}>{children}</Suspense>
  </MapContainer>
}
