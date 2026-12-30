export class ApiError extends Error {
  readonly status: number
  readonly problemCode?: string

  constructor(status: number, problemCode?: string) {
    super(`Request failed (${status})`)
    this.status = status
    this.problemCode = problemCode
  }
}

async function request(url: string, options: RequestInit = {}): Promise<Response> {
  if (options.signal) {
    // Let synchronous observer cleanup cancel a read before it reaches the network.
    await Promise.resolve()
    options.signal.throwIfAborted()
  }
  const response = await fetch(url, {
    ...options,
    credentials: 'same-origin',
    cache: options.cache ?? 'no-store',
  })
  if (!response.ok) {
    const problem: unknown = response.headers.get('Content-Type')?.startsWith('application/problem+json')
      ? await response.json().catch(() => null)
      : null
    const code = problem && typeof problem === 'object' && 'code' in problem && typeof problem.code === 'string'
      ? problem.code
      : undefined
    throw new ApiError(response.status, code)
  }
  return response
}

type ApiRequestOptions = RequestInit & {
  onDownloadProgress?: (fraction: number) => void
  responseType?: 'response'
}

function readBlob(response: Response, onDownloadProgress?: ApiRequestOptions['onDownloadProgress']): Promise<Blob> {
  const length = Number(response.headers.get('Content-Length'))
  const encoding = response.headers.get('Content-Encoding')
  if (!onDownloadProgress || !response.body || !Number.isSafeInteger(length) || length <= 0 ||
      (encoding && encoding !== 'identity')) return response.blob()

  let received = 0
  const stream = response.body.pipeThrough(new TransformStream<Uint8Array, Uint8Array>({
    transform(chunk, controller) {
      received += chunk.byteLength
      onDownloadProgress(Math.min(received / length, 1))
      controller.enqueue(chunk)
    },
  }))
  return new Response(stream, { headers: response.headers }).blob()
}

export async function apiFetch<T>(url: string, { onDownloadProgress, responseType, ...options }: ApiRequestOptions = {}): Promise<T> {
  const headers = new Headers(options.headers)
  const method = (options.method ?? 'GET').toUpperCase()
  if (!['GET', 'HEAD', 'OPTIONS', 'TRACE'].includes(method)) {
    const response = await request('/api/auth/csrf', { signal: options.signal })
    const value: unknown = await response.json()
    if (!value || typeof value !== 'object' || !('token' in value) || typeof value.token !== 'string')
      throw new Error('Invalid CSRF response')
    headers.set('X-CSRF-TOKEN', value.token)
  }
  const response = await request(url, { ...options, headers })
  if (responseType === 'response') return response as T
  if (response.status === 204 || response.status === 205) return undefined as T
  const contentType = response.headers.get('Content-Type')
  if (contentType?.startsWith('image/') || contentType?.startsWith('application/octet-stream') ||
      contentType?.startsWith('application/zip')) return await readBlob(response, onDownloadProgress) as T
  return await response.json() as T
}
