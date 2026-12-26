import { registerHooks } from 'node:module'
import { existsSync, readFileSync } from 'node:fs'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { transformSync } from 'rolldown/utils'
import React from 'react'
import { renderToStaticMarkup } from 'react-dom/server'
import i18next from 'i18next'
import { I18nextProvider } from 'react-i18next'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

const source = new URL('../src/', import.meta.url)
registerHooks({
  resolve(specifier, context, next) {
    let url
    if (specifier.startsWith('@/')) url = new URL(specifier.slice(2), source)
    else if (specifier.startsWith('.') && context.parentURL?.startsWith(source.href)) url = new URL(specifier, context.parentURL)
    if (url) for (const extension of ['', '.ts', '.tsx', '.js'])
      if (existsSync(fileURLToPath(url) + extension)) return next(pathToFileURL(fileURLToPath(url) + extension).href, context)
    return next(specifier, context)
  },
  load(url, context, next) {
    if (url.endsWith('/localization/i18n.ts')) return { format: 'module', source: "export function resolveLanguage(l){return l?.startsWith('fa')?'fa':'en'}", shortCircuit: true }
    if (/\.(svg|png)$/.test(url)) return { format: 'module', source: 'export default ' + JSON.stringify(url), shortCircuit: true }
    if (url.endsWith('.tsx')) return { format: 'module', source: transformSync(fileURLToPath(url), readFileSync(fileURLToPath(url), 'utf8'), { jsx: { runtime: 'automatic' } }).code, shortCircuit: true }
    return next(url, context)
  },
})
const { tacticalMaps } = await import('../src/constants/tactical-maps.ts')
const { worldToMap, worldToMapLatLng, tacticalMapState } = await import('../src/lib/tactical-map.ts')
const { observeTacticalMapViewport } = await import('../src/lib/tactical-map-viewport.ts')
const { TacticalMap } = await import('../src/components/organisms/tactical-map.tsx')
const { tacticalMapEnglish: en, tacticalMapPersian: fa } = await import('../src/localization/tactical-map.ts')
const { TournamentOpeningDuels } = await import('../src/features/tournaments/tournament-opening-duels.tsx')
const { TooltipProvider } = await import('../src/components/ui/tooltip.tsx')
const { en: english } = await import('../src/localization/en.ts')
const { fa: persian } = await import('../src/localization/fa.ts')

test('resize observation stops at map unload before React cleanup and ignores already queued callbacks', () => {
  const OriginalObserver = globalThis.ResizeObserver
  const observers = []
  globalThis.ResizeObserver = class {
    constructor(callback) { this.callback = callback; this.disconnected = false; observers.push(this) }
    observe() {}
    disconnect() { this.disconnected = true }
  }
  try {
    const container = { isConnected: true, clientWidth: 640, clientHeight: 320 }
    let pane = { isConnected: true }
    const listeners = new Set()
    let invalidations = 0, fits = 0
    const map = {
      getContainer: () => container,
      getPane: () => pane,
      on: (event, listener) => { assert.equal(event, 'unload'); listeners.add(listener) },
      off: (event, listener) => listeners.delete(listener),
      invalidateSize: () => { assert.ok(pane, 'a disposed Leaflet map has no map pane'); invalidations++ },
      fitBounds: (receivedBounds, options) => {
        assert.ok(pane)
        assert.deepEqual(receivedBounds, [[0,0],[1024,1024]])
        assert.equal(options.padding, undefined, 'the overview should fit without an artificial gutter')
        fits++
      },
    }
    const bounds = [[0,0],[1024,1024]]
    const cleanup = observeTacticalMapViewport(map, bounds)
    assert.equal(fits, 1)
    observers[0].callback()
    assert.equal(fits, 1, 'a repeated size notification must preserve the current user zoom')
    container.clientWidth = 800
    observers[0].callback()
    assert.equal(fits, 2)
    // Leaflet removes the pane and fires unload before the child's React cleanup.
    pane.isConnected = false
    for (const listener of [...listeners]) listener()
    pane = undefined
    assert.ok(observers[0].disconnected)
    assert.equal(listeners.size, 0)
    observers[0].callback()
    cleanup()
    observers[0].callback()
    assert.equal(fits, 2)
    assert.equal(invalidations, 2)
    // A replayed effect must also reject the already disposed map.
    const replayCleanup = observeTacticalMapViewport(map, bounds)
    observers[1].callback()
    assert.equal(fits, 2)
    replayCleanup()
  } finally { globalThis.ResizeObserver = OriginalObserver }
})

test('viewport skips hidden/detached maps and handles disposal during invalidateSize', () => {
  const OriginalObserver = globalThis.ResizeObserver
  let notify
  globalThis.ResizeObserver = class {
    constructor(callback) { notify = callback }
    observe() {}
    disconnect() {}
  }
  try {
    const container = { isConnected: true, clientWidth: 0, clientHeight: 320 }
    let pane = { isConnected: true }
    let fits = 0, invalidations = 0
    const map = {
      getContainer: () => container, getPane: () => pane, on() {}, off() {},
      invalidateSize: () => { invalidations++; pane = undefined }, fitBounds: () => { fits++ },
    }
    const cleanup = observeTacticalMapViewport(map, [[0,0],[1024,1024]])
    assert.equal(invalidations, 0)
    container.clientWidth = 640
    notify()
    assert.equal(invalidations, 1)
    assert.equal(fits, 0)
    container.isConnected = false
    notify()
    assert.equal(invalidations, 1)
    cleanup()
  } finally { globalThis.ResizeObserver = OriginalObserver }
})

test('CS:S and downloaded Mirage BSP bomb-target landmarks project into the inspected raster footprints', () => {
  const landmarks = [
    ['de_dust2', [-1536,2680,48], [205.4545,159.7727]],
    ['de_dust2', [1160,2480,144], [818.1818,205.2273]],
    ['de_inferno', [1984,432,192.5], [848.125,710]],
    ['de_inferno', [344,2752,192], [506.4583,226.6667]],
    ['de_mirage', [-440.0037689,-2167.999939,-168], [557.99925,776.19999]],
    ['de_mirage', [-2048,256,-151], [236.4,291.4]],
  ]
  for (const [id, world, expected] of landmarks) {
    const map = tacticalMaps[id]
    const point = { x: world[0], y: world[1], z: world[2] }
    const pixel = worldToMap(map, point)
    assert.ok(pixel.inside)
    assert.ok(Math.abs(pixel.x - expected[0]) < 0.001)
    assert.ok(Math.abs(pixel.y - expected[1]) < 0.001)
    assert.equal(pixel.elevation, world[2])
    const latLng = worldToMapLatLng(map, point)
    assert.deepEqual(latLng, [1024 - pixel.y, pixel.x])
  }
  // Dust II rotate=1 is a runtime radar flag, not a second rotation of this raster.
  assert.equal(tacticalMaps.de_dust2.rotation, 0)
  assert.ok(tacticalMaps.de_mirage.edition.includes('de_mirage_csgo_new'))
})

test('transform preserves axes/elevation and rejects nonfinite or off-overview coordinates', () => {
  const map = tacticalMaps.de_dust2
  assert.deepEqual(worldToMapLatLng(map, { ...map.origin, z: 0 }), [1024,0])
  const west = worldToMap(map, { x: map.origin.x - 4.4, y: map.origin.y, z: -64 })
  assert.ok(Math.abs(west.x + 1) < 1e-8)
  assert.equal(west.inside, false)
  assert.equal(worldToMapLatLng(map, { x: 32768, y: 32768, z: 0 }), null)
  assert.equal(worldToMap(map, { x: NaN, y: 0, z: 0 }), null)
  assert.equal(worldToMap(map, { x: 0, y: 0, z: Infinity }), null)
  const turned = worldToMap({ ...map, rotation: 90 }, { ...map.origin, z: 0 })
  assert.ok(Math.abs(turned.x - 1024) < 1e-8 && Math.abs(turned.y) < 1e-8)
})

test('shared map states distinguish no selection, unavailable evidence, verified empty and asset failures', () => {
  const map = tacticalMaps.de_dust2
  assert.equal(tacticalMapState(undefined, undefined, 'ready', 'loaded'), 'noMap')
  assert.equal(tacticalMapState('de_cache', undefined, 'ready', 'loaded'), 'unsupported')
  assert.equal(tacticalMapState(map.id, { ...map, calibrated: false }, 'ready', 'loaded'), 'unsupported')
  assert.equal(tacticalMapState(map.id, { ...map, image: null }, 'ready', 'loaded'), 'assetUnavailable')
  assert.equal(tacticalMapState(map.id, map, 'ready', 'failed'), 'assetFailed')
  assert.equal(tacticalMapState(map.id, map, 'ready', 'loading'), 'loading')
  for (const state of ['loading','unavailable','empty','ready']) assert.equal(tacticalMapState(map.id, map, state, 'loaded'), state)
})

test('English/Persian states render accessible real text without loading Leaflet in server rendering', async () => {
  assert.deepEqual(Object.keys(en).sort(), Object.keys(fa).sort())
  assert.deepEqual(Object.keys(en.states).sort(), Object.keys(fa.states).sort())
  for (const [lng, messages] of [['en',en],['fa',fa]]) {
    const instance = i18next.createInstance()
    await instance.init({ lng, resources: { [lng]: { translation: { tacticalMap: messages } } } })
    for (const [mapId, expected] of [[undefined, messages.states.noMap], ['de_cache', messages.states.unsupported], ['de_dust2', messages.states.loading]]) {
      const html = renderToStaticMarkup(React.createElement(I18nextProvider, { i18n: instance }, React.createElement(TacticalMap, { mapId, state: 'ready' })))
      assert.ok(html.includes('role="status"'))
      assert.ok(html.includes(expected))
      assert.equal(html.includes('tacticalMap.states.'), false)
    }
  }
})

test('tournament composition renders real duel details and preserves missing evidence in both languages', async () => {
  const results = { tournamentId: 'tournament', maps: [{ tournamentMapId: 'map', name: 'de_mirage', players: [], analysisStatus: 'Succeeded' }] }
  const params = { mapId: 'map', team: undefined, player: undefined, side: undefined, role: 'Killer' }
  const event = { tournamentMapId: 'map', map: 'de_mirage', roundSequence: 1, roundNumber: 1, tick: 100, weapon: 'ak47',
    killer: { userId: 'a', name: 'Michael', team: 'Alpha', side: 'CT' }, victim: { userId: 'b', name: 'Vito', team: 'Bravo', side: 'T' },
    killerPosition: { x: -2048, y: 256, z: -151 }, victimPosition: { x: -2000, y: 200, z: -150 }, roundWinner: 'Bravo', positionStatus: 'Complete' }
  for (const [lng, resource] of [['en',english],['fa',persian]]) {
    const instance = i18next.createInstance()
    await instance.init({ lng, resources: { [lng]: { translation: resource } }, interpolation: { escapeValue: false } })
    for (const available of [true,false]) {
      const cache = new QueryClient({ defaultOptions: { queries: { retry: false, staleTime: Infinity } } })
      cache.setQueryData(['tournament-opening-duels', 'tournament', params, ['Succeeded']], {
        eventStatus: available ? 'Complete' : 'NotRecorded', positionStatus: available ? 'Complete' : 'NotRecorded',
        events: available ? [event] : [], matchingEvents: available ? 1 : null, missingPositions: available ? 0 : null,
      })
      const html = renderToStaticMarkup(React.createElement(QueryClientProvider, { client: cache },
        React.createElement(I18nextProvider, { i18n: instance }, React.createElement(TooltipProvider, null, React.createElement(TournamentOpeningDuels, { results })))))
      assert.ok(html.includes(resource.tacticalMap.title))
      assert.ok(html.includes('role="tablist"'))
      assert.ok(html.includes(resource.tacticalMap.openingDuels))
      assert.ok(html.includes(resource.tacticalMap.heatmap))
      assert.ok(html.includes('aria-controls="opening-duel-filters"'))
      assert.equal(html.includes('Michael'), available)
      assert.equal(html.includes('Vito'), available)
      assert.equal(html.includes('tacticalMap.'), false)
      cache.clear()
    }
  }
})

test('heatmap centres negative world cells and renders weighted gradients on the calibrated overview', async () => {
  const hooks = registerHooks({
    resolve(specifier, context, next) {
      if (specifier === 'react-leaflet' && context.parentURL?.endsWith('/map-heatmap-layer.tsx'))
        return { url: 'data:text/javascript,export function SVGOverlay(p){return p.children}', shortCircuit: true }
      return next(specifier, context)
    },
  })
  try {
    const { MapHeatmapLayer } = await import('../src/components/organisms/map-heatmap-layer.tsx')
    const { mapHeatmapPoint } = await import('../src/lib/map-heatmap.ts')
    const cell = { x: '-2', y: '1', count: '4' }
    assert.deepEqual(mapHeatmapPoint(cell, '128'), { x: -192, y: 192, z: 0 })
    const metadata = tacticalMaps.de_dust2
    const position = worldToMapLatLng(metadata, mapHeatmapPoint(cell, 128))
    const report = { status: 'Complete', cellSize: '128', cells: [cell, { x: 0, y: 0, count: 1 }, { x: 999, y: 999, count: 100 }], matchingEvents: 105 }
    const html = renderToStaticMarkup(React.createElement('svg', null, React.createElement(MapHeatmapLayer, {
      report, context: { metadata, project: point => worldToMapLatLng(metadata, point) },
    })))
    assert.equal((html.match(/<circle /g) ?? []).length, 2)
    assert.ok(html.includes(`cx="${position[1]}" cy="${metadata.height - position[0]}"`))
    assert.ok(html.includes('radialGradient'))
    assert.ok(html.includes('opacity="1"'))
    assert.ok(html.includes('opacity="0.625"'))
    assert.ok(html.includes(`r="${128 * 1.5 / metadata.worldUnitsPerPixel}"`))
    assert.equal(html.includes('NaN'), false)
  } finally { hooks.deregister() }
})

test('a suspended visualization keeps its host map mounted instead of suspending the whole viewport', async () => {
  // Model only the Leaflet DOM wrapper; exercise the real viewport's Suspense placement.
  // Lifecycle/renderer behavior is also checked in the live tournament browser.
  const hooks = registerHooks({
    load(url, context, next) {
      if (url.endsWith('.css')) return { format: 'module', source: '', shortCircuit: true }
      if (url.includes('/node_modules/leaflet/')) return { format: 'module', source: 'export const CRS = { Simple: {} }', shortCircuit: true }
      if (url.endsWith('/react-leaflet/lib/index.js')) return { format: 'module', source: `
        import React from 'react';
        export function MapContainer({children}) { return React.createElement('div', {'data-map-container':'mounted'}, children) }
        export function ImageOverlay() { return null }
        export function useMap() { return {} }
      `, shortCircuit: true }
      return next(url, context)
    },
  })
  try {
    const { default: Viewport } = await import('../src/components/organisms/tactical-map-viewport.tsx')
    const WaitingLayer = React.lazy(() => new Promise(() => {}))
    const html = renderToStaticMarkup(React.createElement(React.Suspense, { fallback: React.createElement('p', null, 'entire-map-suspended') },
      React.createElement(Viewport, { metadata: tacticalMaps.de_mirage, label: 'Mirage', onAssetError() {} }, React.createElement(WaitingLayer))))
    assert.ok(html.includes('data-map-container="mounted"'))
    assert.equal(html.includes('entire-map-suspended'), false)
  } finally { hooks.deregister() }
})
