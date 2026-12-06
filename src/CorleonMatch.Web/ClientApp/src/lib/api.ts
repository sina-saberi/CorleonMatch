export class ApiError extends Error {
    readonly status: number

    constructor(status: number) {
        super(`Request failed (${status})`)
        this.status = status
    }
}

export async function request(path: string, init?: RequestInit): Promise<Response> {
    const response = await fetch(`/api${path}`, {
        ...init,
        credentials: 'same-origin',
        cache: 'no-store',
    })
    if (!response.ok) throw new ApiError(response.status)
    return response
}

export async function post(path: string, body?: unknown): Promise<void> {
    const response = await request('/auth/csrf')
    const value: unknown = await response.json()
    if (!value || typeof value !== 'object' || !('token' in value) || typeof value.token !== 'string') throw new Error('Invalid CSRF response')
    const token = value.token
    const headers = new Headers({ 'X-CSRF-TOKEN': token })
    if (body !== undefined) headers.set('Content-Type', 'application/json')
    await request(path, {
        method: 'POST',
        headers,
        body: body === undefined ? undefined : JSON.stringify(body),
    })
}

