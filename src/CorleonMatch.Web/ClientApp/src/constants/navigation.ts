import { ChartNoAxesColumn, House, Settings, Trophy, UserRound, UsersRound } from 'lucide-react'

export const navigationItems = [
  { label: 'Dashboard', href: '/', icon: House, available: true },
  { label: 'Tournaments', href: '/tournaments', icon: Trophy, available: false },
  { label: 'Players', href: '/players', icon: UsersRound, available: false },
  { label: 'Profile', href: '/profile', icon: UserRound, available: false },
  { label: 'Reports', href: '/reports', icon: ChartNoAxesColumn, available: false },
  { label: 'Settings', href: '/settings', icon: Settings, available: false },
] as const

export type NavigationItem = (typeof navigationItems)[number]
