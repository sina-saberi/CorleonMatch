import { registerHooks } from 'node:module'
import { readFileSync, existsSync } from 'node:fs'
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
    if (/\.(png|svg|webp|jpg)$/.test(url)) return { format: 'module', source: 'export default ' + JSON.stringify(url), shortCircuit: true }
    if (url.endsWith('.tsx')) return { format: 'module', source: transformSync(fileURLToPath(url), readFileSync(fileURLToPath(url), 'utf8'), { jsx: { runtime: 'automatic' } }).code, shortCircuit: true }
    return next(url, context)
  },
})
const { BodyHeatmap } = await import('../src/components/organisms/body-heatmap.tsx')
const { silhouetteRegions } = await import('../src/constants/body-regions.ts')
const { TournamentBodyHeatmap } = await import('../src/features/tournaments/tournament-body-heatmap.tsx')
const { TooltipProvider } = await import('../src/components/ui/tooltip.tsx')
const { bodyHeatmapEnglish: en, bodyHeatmapPersian: fa } = await import('../src/localization/body-heatmap.ts')
const { en: english } = await import('../src/localization/en.ts')
const { fa: persian } = await import('../src/localization/fa.ts')

test('body heatmap translation keys and region labels match in English and Persian', () => {
  assert.deepEqual(Object.keys(en).sort(), Object.keys(fa).sort())
  assert.deepEqual(Object.keys(en.regions).sort(), Object.keys(fa.regions).sort())
  for (const resource of [en, fa]) {
    for (const value of Object.values(resource)) if (typeof value === 'string') assert.ok(value.trim())
    for (const region of silhouetteRegions) assert.ok(resource.regions[region].trim())
  }
})

test('SVG distinguishes unavailable and verified zero, scales heat, and provides focusable region targets', () => {
  const regions = silhouetteRegions.map((id, i) => ({ id, label: id, description: id + ' statistics', value: i === 0 ? 1 : i === 1 ? .5 : i === 2 ? null : 0 }))
  const html = renderToStaticMarkup(React.createElement(BodyHeatmap, { regions, selected: 'Head', onSelect() {},
    labels: { title: en.silhouette, legend: en.intensity, low: '0%', high: '100%', zero: en.neutral, unavailable: en.hatched } }))
  assert.equal((html.match(/role="button"/g) ?? []).length, 7)
  assert.equal((html.match(/tabindex="0"/g) ?? []).length, 7)
  assert.equal((html.match(/aria-pressed="true"/g) ?? []).length, 1)
  for (const region of silhouetteRegions) assert.ok(html.includes('aria-label="' + region + ' statistics"'))
  assert.ok(html.includes('fill-opacity="0.5"'))
  assert.ok(html.includes('fill-opacity="0"'))
  assert.equal((html.match(/stroke-dasharray="3 2"/g) ?? []).length, 1)
  assert.ok(html.includes('<linearGradient'))
  assert.equal(html.includes('style='), false)
})

test('tournament report renders verified counts, old revision unavailability and localized numbers without a visual check', async () => {
  const params = { mapId: undefined, team: undefined, player: undefined, weapon: undefined }
  const results = { tournamentId: 'test-tournament', maps: [{ tournamentMapId: 'map-id', name: 'de_dust2', players: [], analysisStatus: 'Succeeded' }] }
  for (const [language, resource] of [['en', english], ['fa', persian]]) {
    const instance = i18next.createInstance()
    await instance.init({ lng: language, resources: { [language]: { translation: resource } }, interpolation: { escapeValue: false } })
    for (const available of [true, false]) {
      const cache = new QueryClient({ defaultOptions: { queries: { retry: false, staleTime: Infinity } } })
      cache.setQueryData(['tournament-body-heatmap', results.tournamentId, params, ['Succeeded']], {
        hitStatus: available ? 'Complete' : 'NotRecorded', damageStatus: available ? 'Complete' : 'NotRecorded',
        totalHits: available ? 12 : null, totalDamage: available ? 200 : null,
        regions: [...silhouetteRegions, 'Generic', 'Unknown', 'Unsupported'].map(region => ({ region,
          hits: available ? region === 'Head' ? 12 : 0 : null, hitPercentage: available ? region === 'Head' ? 1 : 0 : null,
          effectiveEnemyDamage: available ? region === 'Head' ? 200 : 0 : null, damagePercentage: available ? region === 'Head' ? 1 : 0 : null })),
      })
      const html = renderToStaticMarkup(React.createElement(QueryClientProvider, { client: cache },
        React.createElement(I18nextProvider, { i18n: instance }, React.createElement(TooltipProvider, null, React.createElement(TournamentBodyHeatmap, { results })))))
      assert.ok(html.includes(resource.bodyHeatmap.title))
      assert.ok(html.includes('aria-live="polite"'))
      assert.ok(html.includes('aria-controls="body-heatmap-filters"'))
      assert.equal((html.match(/stroke-dasharray="3 2"/g) ?? []).length, available ? 0 : 7)
      assert.equal(html.includes(resource.bodyHeatmap.hitDistribution), available)
      assert.equal(html.includes(resource.bodyHeatmap.damageDistribution), available)
      assert.ok(html.includes(available ? language === 'fa' ? '۱۲' : '>12<' : resource.statisticsPage.states.NotRecorded))
      assert.equal(html.includes('bodyHeatmap.'), false)
      cache.clear()
    }
  }
})
