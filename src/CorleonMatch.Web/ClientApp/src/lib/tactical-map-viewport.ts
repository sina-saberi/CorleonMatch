import type { LatLngBoundsExpression, Map as LeafletMap } from 'leaflet'

/** Stop at Leaflet disposal, which can precede React's child-effect cleanup. */
export function observeTacticalMapViewport(map: LeafletMap, bounds: LatLngBoundsExpression): () => void {
  const container = map.getContainer()
  let active = true
  let width = 0, height = 0
  const usable = () => active && container.isConnected && !!map.getPane('mapPane')?.isConnected &&
    container.clientWidth > 0 && container.clientHeight > 0
  const fit = () => {
    if (!usable()) return
    // ResizeObserver's initial/repeated delivery must not reset a user's zoom.
    if (container.clientWidth === width && container.clientHeight === height) return
    width = container.clientWidth
    height = container.clientHeight
    map.invalidateSize({ pan: false, animate: false })
    // invalidateSize emits events; a consumer may dispose the map synchronously.
    if (usable()) map.fitBounds(bounds, { animate: false })
  }
  const observer = new ResizeObserver(fit)
  const stop = () => {
    active = false
    observer.disconnect()
    map.off('unload', stop)
  }
  map.on('unload', stop)
  observer.observe(container)
  fit()
  return stop
}
