import { test } from 'node:test'
import assert from 'node:assert/strict'
import { QueryClient, QueryObserver } from '@tanstack/react-query'
import { apiFetch } from '../src/lib/api.ts'

test('synchronous observer cleanup and remount dispatch one read', async t => {
  let requests = 0
  t.mock.method(globalThis, 'fetch', async () => {
    requests++
    return Response.json({ id: 'one' })
  })
  const cache = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const observer = new QueryObserver(cache, {
    queryKey: ['strict-mode-read'], queryFn: ({ signal }) => apiFetch('/api/auth/me', { signal }),
  })
  const first = observer.subscribe(() => {})
  first()
  const second = observer.subscribe(() => {})
  try {
    await cache.fetchQuery(observer.options)
    assert.equal(requests, 1)
    assert.deepEqual(observer.getCurrentResult().data, { id: 'one' })
  } finally { second(); cache.clear() }
})

test('already cancelled reads never reach fetch', async t => {
  const fetch = t.mock.method(globalThis, 'fetch', () => { throw new Error('Unexpected request') })
  const controller = new AbortController()
  controller.abort()
  await assert.rejects(apiFetch('/api/tournaments', { signal: controller.signal }), { name: 'AbortError' })
  assert.equal(fetch.mock.callCount(), 0)
})

test('navigation still aborts requests after dispatch', async t => {
  let started
  const dispatched = new Promise(resolve => { started = resolve })
  t.mock.method(globalThis, 'fetch', (_, { signal }) => new Promise((resolve, reject) => {
    signal.addEventListener('abort', () => reject(signal.reason), { once: true })
    started()
  }))
  const controller = new AbortController()
  const read = apiFetch('/api/tournaments', { signal: controller.signal })
  await dispatched
  controller.abort()
  await assert.rejects(read, { name: 'AbortError' })
})

test('socket synchronization reuses an active read with cached data', async t => {
  let complete
  let requests = 0
  t.mock.method(globalThis, 'fetch', () => {
    requests++
    return new Promise(resolve => { complete = () => resolve(Response.json(['current'])) })
  })
  const cache = new QueryClient({ defaultOptions: { queries: { retry: false, staleTime: Infinity } } })
  const queryKey = ['catalog']
  cache.setQueryData(queryKey, ['previous'])
  const observer = new QueryObserver(cache, { queryKey, queryFn: ({ signal }) => apiFetch('/api/tournaments', { signal }) })
  const unsubscribe = observer.subscribe(() => {})
  try {
    const read = observer.refetch()
    await Promise.resolve()
    const synchronized = cache.invalidateQueries({ queryKey }, { cancelRefetch: false })
    assert.equal(requests, 1)
    complete()
    await Promise.all([read, synchronized])
    assert.deepEqual(cache.getQueryData(queryKey), ['current'])
  } finally { unsubscribe(); cache.clear() }
})

test('unsafe requests still obtain a fresh CSRF token and preserve credentials', async t => {
  const calls = []
  t.mock.method(globalThis, 'fetch', async (url, options) => {
    calls.push({ url, options })
    return Response.json(url.endsWith('/csrf') ? { token: 'test-token' } : { saved: true })
  })
  assert.deepEqual(await apiFetch('/api/tournaments', { method: 'POST', body: '{}', signal: new AbortController().signal }), { saved: true })
  assert.deepEqual(calls.map(call => call.url), ['/api/auth/csrf', '/api/tournaments'])
  assert.equal(calls[1].options.headers.get('X-CSRF-TOKEN'), 'test-token')
  assert.ok(calls.every(call => call.options.credentials === 'same-origin'))
})
