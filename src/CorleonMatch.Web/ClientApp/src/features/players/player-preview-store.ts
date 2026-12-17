import { create } from 'zustand'

export type PlayerAccount = { id: string; name: string; username: string; email: string; role: 'Administrator' | 'Player'; rating: number; matches: number; kills: number; deaths: number; wins: number; removed: boolean; disabled?: boolean; avatar?: string; gameIdentity?: string; telegram?: string }
export type AccountInput = Pick<PlayerAccount, 'name' | 'username' | 'email' | 'role' | 'avatar' | 'gameIdentity' | 'telegram'>
type State = { players: PlayerAccount[]; add: (input: AccountInput) => void; edit: (id: string, input: Partial<AccountInput>) => void; remove: (id: string) => void; toggleDisabled: (id:string) => void; ensure: (player:PlayerAccount) => void }
export const usePlayerPreviewStore = create<State>(set => ({
  players: [],
  add: input => set(state => ({ players: [...state.players, { ...input, id: crypto.randomUUID(), rating: 0, matches: 0, kills: 0, deaths: 0, wins: 0, removed: false }] })),
  edit: (id,input) => set(state => ({ players: state.players.map(p => p.id === id && !p.removed ? { ...p, ...input } : p) })),
  ensure: player => set(state => state.players.some(p=>p.id===player.id)?state:{players:[...state.players,player]}),
  toggleDisabled: id => set(state=>({players:state.players.map(p=>p.id===id?{...p,disabled:!p.disabled}:p)})),
  remove: id => set(state => ({ players: state.players.map(p => p.id === id ? { ...p, removed: true } : p) })),
}))

export function temporaryPassword() {
  const bytes = crypto.getRandomValues(new Uint8Array(18))
  return Array.from(bytes, b => b.toString(16).padStart(2,'0')).join('') + 'Aa1!'
}
