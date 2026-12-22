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
  const response = await fetch(url, {
    ...options,
    credentials: 'same-origin',
    cache: 'no-store',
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

export async function apiFetch<T>(url: string, options: RequestInit = {}): Promise<T> {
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
  if (response.status === 204 || response.status === 205) return undefined as T
  if (response.headers.get('Content-Type')?.startsWith('image/') || response.headers.get('Content-Type')?.startsWith('application/octet-stream')) return await response.blob() as T
  return await response.json() as T
}
