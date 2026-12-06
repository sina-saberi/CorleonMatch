import { ChartNoAxesColumn, House, Settings, Trophy, UserRound, UsersRound } from 'lucide-react'

export const navigationItems = [
  { label: 'navigation.dashboard', href: '/', icon: House, available: true },
  { label: 'navigation.tournaments', href: '/tournaments', icon: Trophy, available: false },
  { label: 'navigation.players', href: '/players', icon: UsersRound, available: false },
  { label: 'navigation.profile', href: '/profile', icon: UserRound, available: false },
  { label: 'navigation.reports', href: '/reports', icon: ChartNoAxesColumn, available: false },
  { label: 'navigation.settings', href: '/settings', icon: Settings, available: false },
] as const

export type NavigationItem = (typeof navigationItems)[number]
