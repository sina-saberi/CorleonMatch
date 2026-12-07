import { useTranslation } from 'react-i18next'
import { useSession } from '@/features/auth/auth-queries'
import { assets } from '@/constants/assets'
import { navigationItems } from '@/constants/navigation'
import { NavigationItemView } from '@/components/molecules/navigation-item'

export function AppSidebar() {
  const { t } = useTranslation()
  const { user } = useSession()
  return (
    <aside className="relative hidden h-full w-60 shrink-0 flex-col overflow-hidden border-e bg-sidebar text-sidebar-foreground lg:flex">
      <div className="pointer-events-none absolute inset-0 overflow-hidden" aria-hidden="true">
        <img src={assets.sidebarBackground} alt="" className="h-full w-full object-fill opacity-70" />
        <div className="absolute inset-0 bg-linear-to-b from-sidebar/20 via-sidebar/30 to-sidebar/10" />
      </div>
      <div className="relative flex h-36 shrink-0 flex-col items-center justify-center gap-1 border-b px-4">
        <img src={assets.logo} alt="CorleonMatch" className="h-24 w-40 object-contain" />
        <span className="text-xs text-muted-foreground">Counter-Strike: Source</span>
      </div>
      <nav aria-label={t('navigation.main')} className="relative flex flex-col gap-1 overflow-y-auto [scrollbar-width:thin] p-3">
        {navigationItems.filter(item => item.href !== '/settings' || user?.roles.includes('Administrator')).map(item => <NavigationItemView key={item.href} item={item} />)}
      </nav>
    </aside>
  )
}
