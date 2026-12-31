import { create } from 'zustand'

export const usePulseUiStore = create<{
  active: Record<string, string | null>
  open: (userId: string, id: string) => void
  close: (userId: string) => void
}>(set => ({
  active: {},
  open: (userId, id) => set(state => ({ active: { ...state.active, [userId]: id } })),
  close: userId => set(state => ({ active: { ...state.active, [userId]: null } })),
}))
