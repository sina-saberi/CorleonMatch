import { create } from 'zustand'
import { ApiError } from '@/lib/api'
import { authApi } from './auth-api'
import type { Session } from './auth-types'

type AuthStore = {
  session: Session
  refresh: () => Promise<void>
  login: (username: string, password: string) => Promise<void>
  logout: () => Promise<void>
}

let revision = 0

export const useAuthStore = create<AuthStore>((set) => ({
  session: { status: 'loading' },

  async refresh() {
    const current = ++revision
    set({ session: { status: 'loading' } })
    try {
      const user = await authApi.currentUser()
      if (current === revision)
        set({ session: user ? { status: 'authenticated', user } : { status: 'anonymous' } })
    } catch {
      if (current === revision) set({ session: { status: 'error' } })
    }
  },

  async login(username, password) {
    const current = ++revision
    await authApi.login(username, password)
    const user = await authApi.currentUser()
    if (!user) throw new ApiError(401)
    if (current === revision) set({ session: { status: 'authenticated', user } })
  },

  async logout() {
    const current = ++revision
    try {
      await authApi.logout()
    } catch (error) {
      if (!(error instanceof ApiError && error.status === 401)) throw error
    }
    if (current === revision) set({ session: { status: 'anonymous' } })
  },
}))
