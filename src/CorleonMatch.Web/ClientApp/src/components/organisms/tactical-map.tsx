import { lazy, Suspense, useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { LoaderCircle, Map as MapIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { TacticalMapBoundary } from '@/components/organisms/tactical-map-boundary'
import { tacticalMaps, type TacticalMapMetadata } from '@/constants/tactical-maps'
import { tacticalMapState, worldToMapLatLng, type TacticalMapDataState, type WorldPoint } from '@/lib/tactical-map'

export interface TacticalMapContext {
  metadata: TacticalMapMetadata
  project: (point: WorldPoint) => [number, number] | null
}

const TacticalMapViewport = lazy(() => import('./tactical-map-viewport'))

/** Generic image/viewport/coordinate infrastructure; reporting data belongs to supplied layers. */
export function TacticalMap({ mapId, state, emptyMessage, children }: {
  mapId?: string
  state: TacticalMapDataState
  emptyMessage?: string
  children?: (context: TacticalMapContext) => ReactNode
}) {
  const { t } = useTranslation()
  const metadata = mapId ? tacticalMaps[mapId] : undefined
  const url = metadata?.image ?? ''
  const [asset, setAsset] = useState<{ url: string; status: 'loaded' | 'failed' }>({ url: '', status: 'loaded' })
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    if (!url || !metadata) return
    let active = true
    const image = new Image()
    image.onload = () => { if (active) setAsset({ url, status: image.naturalWidth === metadata.width && image.naturalHeight === metadata.height ? 'loaded' : 'failed' }) }
    image.onerror = () => { if (active) setAsset({ url, status: 'failed' }) }
    image.src = url
    return () => { active = false; image.onload = null; image.onerror = null }
  }, [url, metadata])
  const status = tacticalMapState(mapId, metadata, state, asset.url === url ? asset.status : 'loading')
  if (status !== 'ready' && status !== 'empty' || !metadata || !metadata.image) return <div role="status" className="flex h-80 w-full flex-col items-center justify-center gap-3 rounded-lg border border-dashed bg-muted/30 p-6 text-center text-sm text-muted-foreground md:aspect-square md:h-auto">
    {status === 'loading' ? <LoaderCircle className="size-8 animate-spin"/> : <MapIcon className="size-8"/>}
    <p>{t(`tacticalMap.states.${status}`)}</p>
  </div>
  return <div className="relative isolate min-w-0 overflow-hidden rounded-lg border" dir="ltr">
    <TacticalMapBoundary key={`${metadata.id}:${attempt}`} fallback={<div role="alert" className="flex h-80 w-full flex-col items-center justify-center gap-3 p-6 text-center text-sm text-muted-foreground md:aspect-square md:h-auto">
      <p>{t('tacticalMap.states.mapFailed')}</p>
      <Button variant="outline" onClick={() => setAttempt(value => value + 1)}>{t('tacticalMap.retry')}</Button>
    </div>}>
      <Suspense fallback={<p role="status" className="flex h-80 w-full items-center justify-center text-sm text-muted-foreground md:aspect-square md:h-auto">{t('tacticalMap.states.loading')}</p>}>
        <TacticalMapViewport key={metadata.id} metadata={metadata} label={t('tacticalMap.mapLabel', { map: mapId })} onAssetError={() => setAsset({ url, status: 'failed' })}>
          {status === 'ready' && children?.({ metadata, project: point => worldToMapLatLng(metadata, point) })}
        </TacticalMapViewport>
      </Suspense>
    </TacticalMapBoundary>
    {status === 'empty' && <p role="status" className="pointer-events-none absolute inset-x-3 bottom-3 z-1000 rounded-md border bg-background/95 p-3 text-center text-sm text-muted-foreground">{emptyMessage ?? t('tacticalMap.states.empty')}</p>}
  </div>
}
