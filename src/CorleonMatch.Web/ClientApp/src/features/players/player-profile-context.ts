import { useOutletContext } from 'react-router-dom'
import type { PlayerAccount } from './player-preview-store'

export type PlayerProfileContext = { player: PlayerAccount; self: boolean; administrator: boolean }
export function usePlayerProfile() { return useOutletContext<PlayerProfileContext>() }

export function isOwnPlayer(player: PlayerAccount, user?: {id:string;name:string;roles:string[]}) {
  return !!user && (player.id === user.id || (player.id === 'sina-corleon' && user.roles.includes('Administrator') && ['sina corleon','scorleon'].includes(user.name.toLowerCase())))
}
