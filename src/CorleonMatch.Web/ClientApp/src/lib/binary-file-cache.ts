import { apiFetch } from './api'

const directoryName = 'corleon-replay-cache-v1'
const lifetime = 60 * 60 * 1000
const chunkSize = 4 * 1024 * 1024
const capacity = 2 * 1024 * 1024 * 1024
type Manifest = { version: string; bytes: number; created: number }
type Options = { userId: string; signal?: AbortSignal; onDownloadProgress?: (fraction: number) => void }
class ChangedFile extends Error {}

function storageFailure(error: unknown) {
  return error instanceof DOMException && ['QuotaExceededError', 'SecurityError', 'NotSupportedError',
    'InvalidStateError', 'UnknownError', 'NoModificationAllowedError'].includes(error.name)
}
function missing(error: unknown) { return error instanceof DOMException && error.name === 'NotFoundError' }
async function keyFor(userId: string, url: string) {
  const hash = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(userId + '\n' + url))
  return Array.from(new Uint8Array(hash), byte => byte.toString(16).padStart(2, '0')).join('')
}
async function manifest(entry: FileSystemDirectoryHandle): Promise<Manifest | undefined> {
  try {
    const value: unknown = JSON.parse(await (await (await entry.getFileHandle('manifest.json')).getFile()).text())
    if (value && typeof value === 'object' && 'version' in value && typeof value.version === 'string' &&
      'bytes' in value && typeof value.bytes === 'number' && Number.isSafeInteger(value.bytes) && value.bytes > 0 &&
      'created' in value && typeof value.created === 'number' && Number.isFinite(value.created)) return value as Manifest
  } catch (error) { if (!missing(error) && !(error instanceof SyntaxError)) throw error }
}
async function write(entry: FileSystemDirectoryHandle, name: string, bytes: Blob | string) {
  const file = await entry.getFileHandle(name, { create: true })
  const writer = await file.createWritable()
  try { await writer.write(bytes); await writer.close() }
  catch (error) { await writer.abort().catch(() => undefined); throw error }
  return file.getFile()
}

async function reserve(key: string, expected: Manifest, signal: AbortSignal) {
  return navigator.locks.request(directoryName, async () => {
    signal.throwIfAborted()
    const root = await (await navigator.storage.getDirectory()).getDirectoryHandle(directoryName, { create: true })
    const entries: { key: string; info?: Manifest }[] = []
    for await (const [name, handle] of root.entries()) {
      if (handle.kind === 'directory') entries.push({ key: name, info: await manifest(await root.getDirectoryHandle(name)) })
    }
    const current = entries.find(entry => entry.key === key)?.info
    const now = Date.now()
    const valid = current && current.version === expected.version && current.bytes === expected.bytes &&
      current.created <= now && now - current.created < lifetime
    if (!valid) await root.removeEntry(key, { recursive: true }).catch(error => { if (!missing(error)) throw error })
    let used = entries.filter(entry => entry.key !== key).reduce((sum, entry) => sum + (entry.info?.bytes ?? 0), 0)
    for (const entry of entries.filter(entry => entry.key !== key).sort((a, b) => (a.info?.created ?? 0) - (b.info?.created ?? 0))) {
      const expired = !entry.info || entry.info.created > now || now - entry.info.created >= lifetime
      if (!expired && used + expected.bytes <= capacity) continue
      await navigator.locks.request(directoryName + ':' + entry.key, { ifAvailable: true }, async lock => {
        if (!lock) return
        await root.removeEntry(entry.key, { recursive: true }).catch(error => { if (!missing(error)) throw error })
        used -= entry.info?.bytes ?? 0
      })
    }
    if (used + expected.bytes > capacity) return undefined
    const entry = await root.getDirectoryHandle(key, { create: true })
    if (!valid) await write(entry, 'manifest.json', JSON.stringify(expected))
    return entry
  })
}

async function discard(key: string) {
  await navigator.locks.request(directoryName, async () => {
    try {
      const root = await (await navigator.storage.getDirectory()).getDirectoryHandle(directoryName)
      await root.removeEntry(key, { recursive: true })
    } catch (error) { if (!missing(error) && !storageFailure(error)) throw error }
  })
}

function range(response: Response) {
  const value = /^bytes (\d+)-(\d+)\/(\d+)$/.exec(response.headers.get('Content-Range') ?? '')
  if (!value) throw new Error('Invalid binary range response')
  const [start, end, bytes] = value.slice(1).map(Number)
  if (![start, end, bytes].every(Number.isSafeInteger) || start < 0 || end < start || bytes <= end)
    throw new Error('Invalid binary range length')
  return { start, end, bytes }
}

async function load(url: string, key: string | undefined, signal: AbortSignal, progress?: Options['onDownloadProgress']): Promise<Blob> {
  // Even a complete local copy must pass the endpoint's current authorization and version check.
  const probe = await apiFetch<Response>(url, { signal, headers: { Range: 'bytes=0-0' }, responseType: 'response' })
  if (probe.status === 200) { const blob = await probe.blob(); progress?.(1); return blob }
  const size = range(probe)
  const version = probe.headers.get('ETag')
  if (probe.status !== 206 || size.start !== 0 || size.end !== 0 || !version || (await probe.arrayBuffer()).byteLength !== 1)
    throw new Error('Binary server did not provide a versioned range')
  let entry: FileSystemDirectoryHandle | undefined
  if (key) {
    try { entry = await reserve(key, { version, bytes: size.bytes, created: Date.now() }, signal) }
    catch (error) { if (!storageFailure(error)) throw error }
  }
  const parts: Blob[] = []
  for (let start = 0, index = 0; start < size.bytes; start += chunkSize, index++) {
    signal.throwIfAborted()
    const end = Math.min(start + chunkSize, size.bytes) - 1
    const name = 'chunk-' + index
    let blob: Blob | undefined
    if (entry) {
      try {
        const existing = await (await entry.getFileHandle(name)).getFile()
        if (existing.size === end - start + 1) blob = existing
      } catch (error) {
        if (storageFailure(error)) entry = undefined
        else if (!missing(error)) throw error
      }
    }
    if (!blob) {
      const response = await apiFetch<Response>(url, { signal, headers: { Range: `bytes=${start}-${end}` }, responseType: 'response' })
      if (response.status !== 206 || response.headers.get('ETag') !== version) {
        await response.body?.cancel()
        throw new ChangedFile('Binary changed during download')
      }
      const received = range(response)
      if (received.start !== start || received.end !== end || received.bytes !== size.bytes)
        throw new ChangedFile('Binary range changed during download')
      blob = await response.blob()
      if (blob.size !== end - start + 1) throw new Error('Incomplete binary chunk')
      if (entry) {
        try { blob = await write(entry, name, blob) }
        catch (error) { if (storageFailure(error)) entry = undefined; else throw error }
      }
    }
    parts.push(blob)
    progress?.((end + 1) / size.bytes)
  }
  signal.throwIfAborted()
  return new Blob(parts, { type: 'application/octet-stream' })
}

export async function cachedBinaryFile(url: string, { userId, signal, onDownloadProgress }: Options): Promise<Blob> {
  if (!userId) throw new Error('An authenticated user is required for replay caching')
  const cancel = new AbortController()
  const channel = typeof BroadcastChannel === 'undefined' ? undefined : new BroadcastChannel(directoryName)
  if (channel) channel.onmessage = () => cancel.abort()
  const active = signal ? AbortSignal.any([signal, cancel.signal]) : cancel.signal
  const supported = !!navigator.storage?.getDirectory && !!navigator.locks
  const key = supported ? await keyFor(userId, url) : undefined
  const download = async () => {
    for (let attempt = 0; ; attempt++) {
      try { return await load(url, key, active, onDownloadProgress) }
      catch (error) {
        if (!(error instanceof ChangedFile) || attempt > 0) throw error
        if (key) await discard(key)
      }
    }
  }
  try {
    return key ? await navigator.locks.request(directoryName + ':' + key, { signal: active }, download) : await download()
  } finally { channel?.close() }
}

export async function clearBinaryFileCache() {
  if (typeof BroadcastChannel !== 'undefined') {
    const channel = new BroadcastChannel(directoryName)
    channel.postMessage('clear')
    channel.close()
  }
  if (!navigator.storage?.getDirectory || !navigator.locks) return
  await navigator.locks.request(directoryName, async () => {
    try { await (await navigator.storage.getDirectory()).removeEntry(directoryName, { recursive: true }) }
    catch (error) { if (!missing(error) && !storageFailure(error)) throw error }
  })
}

export async function forgetBinaryFile(url: string, userId: string) {
  if (!navigator.storage?.getDirectory || !navigator.locks) return
  const key = await keyFor(userId, url)
  await navigator.locks.request(directoryName + ':' + key, () => discard(key))
}
