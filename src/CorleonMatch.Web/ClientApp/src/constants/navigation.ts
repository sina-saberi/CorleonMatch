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
  const grants = user?.grantedPermissions ?? []
  if (href === '/settings') return user?.roles?.includes('Administrator') || ['roles.manage','telegram.manage','audit.view'].some(p => grants.includes(p))
  if (href === '/players' && grants.includes('users.manage')) return true
  if (href === '/tournaments' && ['tournaments.create','tournaments.manage.own','tournaments.manage.all','agents.manage'].some(p => grants.includes(p))) return true
  const permission = { '/tournaments': 'tournaments.view', '/players': 'players.view', '/reports': 'reports.view' }[href]
  return !!permission && !!user?.grantedPermissions?.includes(permission)
}