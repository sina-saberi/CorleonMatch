import { test } from 'node:test'
import assert from 'node:assert/strict'
import { createServer } from 'node:http'
import { spawn } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync, existsSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve, sep } from 'node:path'
import { transformSync } from 'rolldown/utils'

// Test real OPFS and Web Locks in an isolated browser profile; no user account or application database is involved.
test('native OPFS replay cache survives refresh, resumes chunks and enforces expiry/version/user boundaries', { timeout: 90000 }, async t => {
  const chrome = process.env.CORLEONMATCH_TEST_BROWSER ?? [
    'C:/Program Files/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  ].find(existsSync)
  assert.ok(chrome, 'Set CORLEONMATCH_TEST_BROWSER to a Chromium browser executable')
  const profile = mkdtempSync(join(tmpdir(), 'corleon-opfs-test-'))
  const data = Buffer.alloc(8 * 1024 * 1024 + 17, 73)
  const requests = []
  let version = 'v1'
  let denied = false
  let hold = false
  let held
  let changed = false
  const modules = new Map(['binary-file-cache', 'api'].map(name => {
    const url = new URL('../src/lib/' + name + '.ts', import.meta.url)
    return ['/lib/' + name, transformSync(url.pathname, readFileSync(url, 'utf8'), {}).code]
  }))
  const server = createServer((request, response) => {
    const path = new URL(request.url, 'http://localhost').pathname
    if (modules.has(path)) {
      response.writeHead(200, { 'Content-Type': 'text/javascript' }); response.end(modules.get(path)); return
    }
    if (path === '/') { response.writeHead(200, { 'Content-Type': 'text/html' }); response.end('<!doctype html><title>OPFS test</title>'); return }
    if (!path.startsWith('/binary/')) { response.writeHead(404); response.end(); return }
    const range = /^bytes=(\d+)-(\d+)$/.exec(request.headers.range ?? '')
    requests.push({ path, range: request.headers.range })
    if (denied) { response.writeHead(403); response.end(); return }
    assert.ok(range)
    const start = Number(range[1]), end = Math.min(Number(range[2]), data.length - 1)
    if (hold && start === 4 * 1024 * 1024) { held?.(); return }
    if (changed && start === 4 * 1024 * 1024) { version = 'v2'; changed = false }
    response.writeHead(206, { 'Content-Type': 'application/octet-stream', 'Content-Range': `bytes ${start}-${end}/${data.length}`,
      'Content-Length': end - start + 1, ETag: '"' + version + '"' })
    response.end(data.subarray(start, end + 1))
  })
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve))
  const origin = 'http://127.0.0.1:' + server.address().port
  let processHandle, socket
  const pending = new Map(), events = new Map()
  let id = 0
  function command(method, params = {}) {
    return new Promise((resolve, reject) => {
      const current = ++id; pending.set(current, { resolve, reject }); socket.send(JSON.stringify({ id: current, method, params }))
    })
  }
  const event = name => new Promise(resolve => events.set(name, resolve))
  async function evaluate(expression) {
    const result = await command('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true })
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description ?? result.exceptionDetails.text)
    return result.result.value
  }
  const load = (name = 'file', userId = 'user-a') => evaluate(`(async () => {
    const cache = await import('/lib/binary-file-cache');
    const blob = await cache.cachedBinaryFile(${JSON.stringify(origin + '/binary/' + name)}, {userId:${JSON.stringify(userId)}});
    const bytes = new Uint8Array(await blob.arrayBuffer()); return {size:bytes.length,first:bytes[0],last:bytes.at(-1)};
  })()`)
  async function reload() {
    const loaded = event('Page.loadEventFired'); await command('Page.reload'); await loaded
  }
  try {
    processHandle = spawn(chrome, ['--headless=new', '--no-first-run', '--no-default-browser-check', '--remote-debugging-port=0',
      '--user-data-dir=' + profile, 'about:blank'], { windowsHide: true, stdio: ['ignore', 'ignore', 'pipe'] })
    const endpoint = await new Promise((resolve, reject) => {
      let output = ''
      processHandle.stderr.on('data', bytes => { output += bytes; const found = /DevTools listening on (ws:\/\/[^\s]+)/.exec(output); if (found) resolve(found[1]) })
      processHandle.once('error', reject)
      processHandle.once('exit', code => reject(new Error('Browser exited: ' + code)))
    })
    const targets = await (await fetch(endpoint.replace(/^ws:/, 'http:').replace(/\/devtools\/browser\/.*/, '/json/list'))).json()
    socket = new WebSocket(targets.find(target => target.type === 'page').webSocketDebuggerUrl)
    await new Promise(resolve => socket.addEventListener('open', resolve, { once: true }))
    socket.addEventListener('message', ({ data }) => {
      const message = JSON.parse(data)
      if (message.id) {
        const request = pending.get(message.id); pending.delete(message.id)
        if (message.error) request?.reject(new Error(message.error.message)); else request?.resolve(message.result)
      } else if (events.has(message.method)) { events.get(message.method)(message.params); events.delete(message.method) }
    })
    await command('Page.enable')
    const loaded = event('Page.loadEventFired'); await command('Page.navigate', { url: origin }); await loaded
    await t.test('fresh download commits exact binary chunks', async () => {
      assert.deepEqual(await load(), { size: data.length, first: 73, last: 73 })
      assert.deepEqual(requests.map(r => r.range), ['bytes=0-0', 'bytes=0-4194303', 'bytes=4194304-8388607', 'bytes=8388608-8388624'])
    })
    await t.test('refresh reuses completed OPFS files after a one-byte authorization probe', async () => {
      requests.length = 0; await reload(); await load()
      assert.deepEqual(requests.map(r => r.range), ['bytes=0-0'])
    })
    await t.test('refresh mid-download resumes after the last committed chunk', async () => {
      hold = true
      const waiting = new Promise(resolve => { held = resolve })
      const interrupted = load('resume').catch(() => undefined)
      await waiting
      await reload(); await interrupted
      hold = false; requests.length = 0
      await load('resume')
      assert.deepEqual(requests.map(r => r.range), ['bytes=0-0', 'bytes=4194304-8388607', 'bytes=8388608-8388624'])
    })
    await t.test('a different user cannot reuse another user cache entry', async () => {
      requests.length = 0; await load('file', 'user-b'); assert.equal(requests.length, 4)
    })
    await t.test('expired files are downloaded again', async () => {
      await evaluate(`(async () => {
        const root=await (await navigator.storage.getDirectory()).getDirectoryHandle('corleon-replay-cache-v1');
        for await(const [,entry] of root.entries()) {
          const handle=await entry.getFileHandle('manifest.json');const value=JSON.parse(await (await handle.getFile()).text());
          value.created=Date.now()-3600001;const writer=await handle.createWritable();await writer.write(JSON.stringify(value));await writer.close();
        }
      })()`)
      requests.length = 0; await load(); assert.equal(requests.length, 4)
    })
    await t.test('new file versions replace cached chunks', async () => {
      version = 'v2'; requests.length = 0; await load(); assert.equal(requests.length, 4)
    })
    await t.test('a version change during download restarts without combining revisions', async () => {
      version = 'v1'; changed = true; requests.length = 0; await load('changing')
      assert.equal(requests.filter(r => r.range === 'bytes=0-0').length, 2)
      assert.equal(requests.filter(r => r.range === 'bytes=0-4194303').length, 2)
    })
    await t.test('revoked access rejects an otherwise complete cached copy', async () => {
      denied = true; await assert.rejects(load(), /403/); denied = false
    })
    await t.test('logout cleanup removes the cache', async () => {
      await evaluate(`(async()=>{await (await import('/lib/binary-file-cache')).clearBinaryFileCache()})()`)
      requests.length = 0; await load(); assert.equal(requests.length, 4)
    })
    await t.test('storage quota failures retain playback through an uncached download', async () => {
      await evaluate(`globalThis.originalDirectory=navigator.storage.getDirectory.bind(navigator.storage);
        navigator.storage.getDirectory=async()=>{throw new DOMException('Full','QuotaExceededError')}`)
      requests.length = 0; await load('quota'); assert.equal(requests.length, 4)
      await evaluate('navigator.storage.getDirectory=globalThis.originalDirectory')
    })
  } finally {
    socket?.close()
    if (processHandle && processHandle.exitCode === null) {
      const exited = new Promise(resolve => processHandle.once('exit', resolve)); processHandle.kill(); await exited
    }
    server.closeAllConnections(); await new Promise(resolve => server.close(resolve))
    const resolved = resolve(profile), base = resolve(tmpdir()) + sep
    assert.ok(resolved.startsWith(base) && resolved.includes('corleon-opfs-test-'))
    rmSync(resolved, { recursive: true, force: true, maxRetries: 10, retryDelay: 100 })
  }
})
