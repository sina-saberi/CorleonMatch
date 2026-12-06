import { useTranslation } from 'react-i18next'
import { assets } from '@/constants/assets'
import { navigationItems } from '@/constants/navigation'
import { NavigationItemView } from '@/components/molecules/navigation-item'

export function AppSidebar() {
  const { t } = useTranslation()
  return (
    <aside className="relative hidden h-full w-60 shrink-0 flex-col overflow-hidden border-e bg-sidebar text-sidebar-foreground lg:flex">
      <div className="pointer-events-none absolute inset-x-0 bottom-0 h-3/5 overflow-hidden" aria-hidden="true">
        <img src={assets.sidebarBackground} alt="" className="h-full w-full object-cover object-bottom opacity-70" />
        <div className="absolute inset-0 bg-linear-to-b from-sidebar via-sidebar/20 to-sidebar/10" />
      </div>
      <div className="relative flex h-36 shrink-0 flex-col items-center justify-center gap-1 border-b px-4">
        <img src={assets.logo} alt="CorleonMatch" className="h-24 w-40 object-contain" />
        <span className="text-xs text-muted-foreground">Counter-Strike: Source</span>
      </div>
      <nav aria-label={t('navigation.main')} className="relative flex flex-col gap-1 overflow-y-auto p-3">
        {navigationItems.map(item => <NavigationItemView key={item.href} item={item} />)}
      </nav>
    </aside>
  )
}
