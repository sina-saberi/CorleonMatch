import type { AuthenticatedUser } from '@/api/generated/models'
import { ChartNoAxesColumn, House, Settings, Trophy, UsersRound } from 'lucide-react'

export const navigationItems = [
  { label: 'navigation.dashboard', href: '/', icon: House, available: true },
  { label: 'navigation.tournaments', href: '/tournaments', icon: Trophy, available: true },
  { label: 'navigation.players', href: '/players', icon: UsersRound, available: true },
  { label: 'navigation.reports', href: '/reports', icon: ChartNoAxesColumn, available: true },
  { label: 'navigation.settings', href: '/settings', icon: Settings, available: true },
] as const

export type NavigationItem = (typeof navigationItems)[number]

export function canNavigate(user: AuthenticatedUser | undefined, href: string) {
  if (href === '/') return true
  if (user?.roles.includes('Administrator')) return true
  const permission = { '/tournaments': 'tournaments.view', '/players': 'players.view', '/reports': 'reports.view' }[href]
  return !!permission && !!user?.grantedPermissions?.includes(permission)
}