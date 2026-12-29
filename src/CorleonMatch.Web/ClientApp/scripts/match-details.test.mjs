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
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

const source=new URL('../src/',import.meta.url)
registerHooks({
  resolve(specifier,context,next){
    let url
    if(specifier.startsWith('@/'))url=new URL(specifier.slice(2),source)
    else if(specifier.startsWith('.')&&context.parentURL?.startsWith(source.href))url=new URL(specifier,context.parentURL)
    if(url){
      for(const extension of ['', '.ts','.tsx','.js'])if(existsSync(fileURLToPath(url)+extension))return next(pathToFileURL(fileURLToPath(url)+extension).href,context)
    }
    return next(specifier,context)
  },
  load(url,context,next){
    if(url.endsWith('/localization/i18n.ts'))return {format:'module',source:"export function resolveLanguage(l){return l?.startsWith('fa')?'fa':'en'}",shortCircuit:true}
    if(/\.(png|svg|webp|jpg)$/.test(url))return {format:'module',source:'export default '+JSON.stringify(url),shortCircuit:true}
    if(url.endsWith('.tsx'))return {format:'module',source:transformSync(fileURLToPath(url),readFileSync(fileURLToPath(url),'utf8'),{jsx:{runtime:'automatic'}}).code,shortCircuit:true}
    return next(url,context)
  },
})

const { en } = await import('../src/localization/en.ts')
const { fa } = await import('../src/localization/fa.ts')
const { MatchControls } = await import('../src/components/organisms/match-controls.tsx')
const { MatchTeams } = await import('../src/components/organisms/match-teams.tsx')
const { TournamentCard } = await import('../src/features/tournaments/tournament-card.tsx')
const { catalogPresentation } = await import('../src/features/tournaments/tournament-data.ts')
const { PlayersPage } = await import('../src/features/players/players-page.tsx')
const { getGetTournamentPlayerCatalogQueryKey } = await import('../src/api/generated/tournament-administration/tournament-administration.ts')
const { getGetCurrentUserQueryKey } = await import('../src/api/generated/authentication/authentication.ts')
const { CasualMatchPage } = await import('../src/features/casual-matches/casual-match-page.tsx')
const { reconcileCasualRoster } = await import('../src/features/casual-matches/casual-roster-data.ts')
const { casualMatchFormValues, casualMatchSettings } = await import('../src/features/casual-matches/casual-match-form-data.ts')
const { canApplyCasualMatchAction } = await import('../src/features/casual-matches/casual-match-actions-policy.ts')
const { getGetCasualMatchQueryKey } = await import('../src/api/generated/casual-matches/casual-matches.ts')
const { getGetTournamentAgentStatusQueryKey } = await import('../src/api/generated/tournament-operations/tournament-operations.ts')
const match = {
  id: 'casual-fixture', version: 'version-one', name: 'Casual fixture', kind: 1, map: 'de_dust2', status: 'Upcoming', phase: null,
  canManage: true, archived: false, canEditConfiguration: true, endpoint: null, alpha: null, bravo: null, description: 'Match description', deathmatchMinutes: null,
  capacity: 8, restrictedWeapons: [],
  configuration: { rounds: 16, switchAfter: 8, roundTime: 120, buyTime: 30, freezeTime: 5, bombTime: 35, startMoney: 800, friendlyFire: false, recordSourceTv: true },
  players: [{ userId: 'one', name: 'One', isBot: false, team: 'Alpha', kills: null, deaths: null }, { userId: 'two', name: 'Two', isBot: true, team: 'Bravo', kills: null, deaths: null }],
}
const allowed = { startAction: 'start', canStart: true, canReset: true, canPause: false, canResume: false, canJoin: false, canRecover: false, canFinish: false }
test('tournament cards render catalog summaries without a query provider or report requests', async () => {
  for (const language of ['en', 'fa']) {
    const i18n = i18next.createInstance()
    await i18n.init({ lng: language, resources: { en: { translation: en }, fa: { translation: fa } } })
    const tournament = catalogPresentation({ id: 'cup', name: 'Catalog Cup', status: 'Completed', archived: false,
      scheduledDate: '2026-12-29', scheduledTime: '18:00:00', capacity: 10, playerCount: 10, maps: ['de_dust2'],
      completedMatches: 1, mapProgressAvailable: true, winner: 'Draw' })
    const html = renderToStaticMarkup(React.createElement(I18nextProvider, { i18n },
      React.createElement(MemoryRouter, {}, React.createElement(TournamentCard, { tournament }))))
    assert.match(html, /Catalog Cup/)
    assert.ok(html.includes(language === 'fa' ? fa.matchResults.draw : en.matchResults.draw))
    assert.equal(tournament.completedMatches, 1)
    assert.equal(tournament.mapProgressAvailable, true)
  }
})
test('players list renders career metrics from its catalog without observing historical reports', async () => {
  const cache = new QueryClient({ defaultOptions: { queries: { retry: false, staleTime: Infinity } } })
  const observed = []
  cache.getQueryCache().subscribe(event => { if (event.type === 'added') observed.push(event.query.queryKey) })
  cache.setQueryData(getGetCurrentUserQueryKey(), { id: 'viewer', name: 'Viewer', grantedPermissions: ['players.view', 'reports.view', 'tournaments.view'] })
  cache.setQueryData(getGetTournamentPlayerCatalogQueryKey(), [{ id: 'player', displayName: 'Catalog Player', isBot: false,
    avatarUrl: null, matches: 4, kd: '2.5', winRate: '0.75', rating: '1.23' }])
  const html = await render(React.createElement(PlayersPage), { cache, path: '/players' })
  assert.match(html, /Catalog Player/)
  assert.match(html, /2\.50/)
  assert.match(html, /75%/)
  assert.match(html, /1\.23/)
  assert.ok(observed.every(key => key[0] === getGetCurrentUserQueryKey()[0] || key[0] === getGetTournamentPlayerCatalogQueryKey()[0]))
})
async function render(element, { language = 'en', path = '/', cache = new QueryClient({ defaultOptions: { queries: { retry: false } } }) } = {}) {
  const i18n = i18next.createInstance()
  await i18n.init({ lng: language, fallbackLng: 'en', resources: { en: { translation: en }, fa: { translation: fa } }, interpolation: { escapeValue: false } })
  const html = renderToStaticMarkup(React.createElement(I18nextProvider, { i18n },
    React.createElement(QueryClientProvider, { client: cache }, React.createElement(MemoryRouter, { initialEntries: [path] }, element))))
  cache.clear()
  return html
}
function buttons(html) {
  return [...html.matchAll(/<button\b([^>]*)>([\s\S]*?)<\/button>/g)].map(([, attributes, content]) => ({ disabled: /\sdisabled(?:=|\s|$)/.test(attributes), label: content.replace(/<[^>]*>/g, '') }))
}
test('roster additions fill the smaller team, retain saved positions and avoid duplicate players', () => {
  const teams = [['a', 'b'], ['c']]
  assert.deepEqual(reconcileCasualRoster(teams, [], ['d', 'd'], false), [['a', 'b'], ['c', 'd']])
  assert.deepEqual(teams, [['a', 'b'], ['c']])
  assert.deepEqual(reconcileCasualRoster([[], []], [], ['first', 'second'], false), [['first'], ['second']])
})

test('casual edit values preserve saved rules and submit configuration without roster or identity fields', () => {
  const saved = { ...match, name: 'Existing name', map: 'de_inferno', capacity: '12', restrictedWeapons: ['awp'] }
  const values = casualMatchFormValues('en', saved)
  assert.equal(values.name, saved.name)
  assert.deepEqual(values.maps, ['de_inferno'])
  assert.equal(values.capacity, 12)
  assert.equal(values.roundTime, 120)
  assert.equal(values.warmup.enabled, false)
  const payload = casualMatchSettings(values, 'casual')
  assert.equal(payload.roundTime, 120)
  assert.deepEqual(payload.restrictedWeapons, ['awp'])
  for (const key of ['id', 'kind', 'players', 'alpha', 'bravo', 'expectedVersion', 'deathmatchMinutes']) assert.ok(!(key in payload))
  values.restrictedWeapons.push('usp')
  assert.deepEqual(saved.restrictedWeapons, ['awp'])
})

test('deathmatch editing preserves duration and omits hidden round settings', () => {
  const values = casualMatchFormValues('fa', { ...match, kind: 2, deathmatchMinutes: '17' })
  const payload = casualMatchSettings(values, 'deathmatch')
  assert.equal(payload.deathmatchMinutes, 17)
  for (const key of ['rounds', 'switchAfter', 'roundTime', 'buyTime', 'freezeTime', 'bombTime', 'startMoney']) assert.ok(!(key in payload))
})

test('casual actions follow lifecycle status, permission and archive restrictions', () => {
  for (const status of ['Upcoming', 'Ongoing', 'Completed', 'Aborted', 'Cancelled', 'Unknown']) {
    for (const canManage of [false, true]) for (const archived of [false, true]) {
      const current = { ...match, status, canManage, archived }
      assert.equal(canApplyCasualMatchAction(current, 'abort'), canManage && !archived && status === 'Ongoing')
      assert.equal(canApplyCasualMatchAction(current, 'archive'), canManage && !archived && ['Upcoming', 'Completed', 'Aborted', 'Cancelled'].includes(status))
    }
  }
})
test('bot changes preserve humans and retained bots, and keep both teams populated after removal', () => {
  const teams = [['human-a', 'human-b'], ['bot-a', 'bot-b']]
  assert.deepEqual(reconcileCasualRoster(teams, ['bot-a', 'bot-b'], ['bot-b', 'bot-c'], true), [['human-a', 'human-b'], ['bot-b', 'bot-c']])
  assert.deepEqual(reconcileCasualRoster(teams, ['bot-a', 'bot-b'], [], true), [['human-a'], ['human-b']])
  assert.deepEqual(teams, [['human-a', 'human-b'], ['bot-a', 'bot-b']])
})
test('Agent controls remain visible but disabled when unavailable or executing a command', async () => {
  for (const props of [{ controls: null, pending: false }, { controls: allowed, pending: true }]) {
    const html = await render(React.createElement(MatchControls, { ...props, standalone: true, canStop: true, execute: async () => ({ succeeded: true, code: 'OK' }) }))
    assert.equal(buttons(html).length, 7)
    assert.ok(buttons(html).every(button => button.label !== en.casualMatches.finish))
    assert.ok(buttons(html).every(button => button.disabled))
  }
})
test('Agent availability and the roster start guard independently control actions', async () => {
  const html = await render(React.createElement(MatchControls, { controls: allowed, pending: false, standalone: true, startBlocked: true, execute: async () => ({ succeeded: true, code: 'OK' }) }))
  assert.equal(buttons(html).find(button => button.label === en.matchResults.start)?.disabled, true)
  assert.equal(buttons(html).find(button => button.label === en.matchResults.resetMap)?.disabled, false)
  assert.equal(buttons(html).find(button => button.label === en.matchResults.pause)?.disabled, true)
})
test('team board exposes swap controls before play and locks the same cards afterwards', async () => {
  const props = { players: [{ id: 'one', name: 'One', isBot: false }, { id: 'two', name: 'Two', isBot: true }], teams: [['one'], ['two']], capacity: 8,
    pending: false, failed: false, removing: false, balance: { ratings: new Map([['one', 1], ['two', 1]]), estimated: true, available: true, loading: false, failed: false }, onTeamsChange: () => {} }
  const editable = await render(React.createElement(MatchTeams, { ...props, canEdit: true }))
  assert.match(editable, /draggable="true"/)
  assert.match(editable, /Swap or drag One/)
  const locked = await render(React.createElement(MatchTeams, { ...props, canEdit: false }))
  assert.doesNotMatch(locked, /draggable="true"/)
  assert.match(locked, /One/)
  assert.match(locked, /Two/)
})
test('casual detail uses the shared layout, maps and team management in English and Persian', async () => {
  for (const language of ['en', 'fa']) {
    const cache = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    cache.setQueryData(getGetCasualMatchQueryKey(match.id), match)
    cache.setQueryData(getGetTournamentAgentStatusQueryKey(match.id), { available: true, code: 'Ready', controls: allowed })
    const html = await render(React.createElement(Routes, {}, React.createElement(Route, { path: '/matches/:id', element: React.createElement(CasualMatchPage) })), { language, path: '/matches/' + match.id, cache })
    assert.match(html, /2xl:grid-cols-4/)
    assert.match(html, /Casual fixture/)
    assert.match(html, /draggable="true"/)
    assert.match(html, /Dust2/)
    assert.ok(html.includes(language === 'fa' ? fa.tournamentTeams.addPlayers : en.tournamentTeams.addPlayers))
    assert.doesNotMatch(html, /Save teams/)
    assert.ok(!buttons(html).some(button => button.label === (language === 'fa' ? fa.casualMatches.stop : en.casualMatches.stop)))
    assert.ok(buttons(html).some(button => button.label === (language === 'fa' ? fa.tournamentActions.title : en.tournamentActions.title)))
  }
})

test('archived upcoming matches retain readable history and hide operational and roster editing controls', async () => {
  const cache = new QueryClient()
  cache.setQueryData(getGetCasualMatchQueryKey(match.id), { ...match, archived: true, canEditConfiguration: false })
  const html = await render(React.createElement(Routes, {}, React.createElement(Route, { path: '/matches/:id', element: React.createElement(CasualMatchPage) })), { path: '/matches/' + match.id, cache })
  assert.doesNotMatch(html, /draggable="true"/)
  assert.ok(!html.includes(en.matchResults.resetMap))
  assert.match(html, /Archived/)
  assert.match(html, /One/)
  assert.match(html, /Two/)
})
test('finished casual matches retain shared read-only teams and hide Agent controls', async () => {
  const cache = new QueryClient()
  cache.setQueryData(getGetCasualMatchQueryKey(match.id), { ...match, status: 'Completed', phase: 'Completed', alpha: 10, bravo: 6 })
  const html = await render(React.createElement(Routes, {}, React.createElement(Route, { path: '/matches/:id', element: React.createElement(CasualMatchPage) })), { path: '/matches/' + match.id, cache })
  assert.doesNotMatch(html, /draggable="true"/)
  assert.ok(!html.includes(en.matchResults.resetMap))
  assert.match(html, /One/)
  assert.match(html, /Two/)
})
