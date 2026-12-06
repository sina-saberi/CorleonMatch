import { ApiError, request, post } from '@/lib/api'
import type { AuthenticatedUser } from './auth-types'

function isUser(value: unknown): value is AuthenticatedUser {
  if (!value || typeof value !== 'object') return false
  const user = value as Record<string, unknown>
  return typeof user.id === 'string' && typeof user.name === 'string'
    && Array.isArray(user.roles) && user.roles.every(role => typeof role === 'string')
}

export const authApi = {
  async currentUser(): Promise<AuthenticatedUser | null> {
    try {
      const value: unknown = await (await request('/auth/me')).json()
      if (!isUser(value)) throw new Error('Invalid session response')
      return value
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) return null
      throw error
    }
  },
  login: (userName: string, password: string) => post('/auth/login', { userName, password }),
  logout: () => post('/auth/logout'),
}
