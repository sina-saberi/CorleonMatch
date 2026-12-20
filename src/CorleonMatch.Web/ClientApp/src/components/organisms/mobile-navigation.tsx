import { useTranslation } from 'react-i18next'
import { useEffect, useState } from 'react'
import { useSession } from '@/features/auth/auth-queries'
import { Ellipsis } from 'lucide-react'
import { navigationItems, canNavigate } from '@/constants/navigation'
import { NavigationItemView } from '@/components/molecules/navigation-item'
import { BottomSheet } from '@/components/molecules/bottom-sheet'
import { Button } from '@/components/ui/button'

export function MobileNavigation() {
  const { t } = useTranslation()
  const [expanded, setExpanded] = useState(false)
  const { user } = useSession()
  const primaryItems = navigationItems.slice(0, 3).filter(item => canNavigate(user, item.href))
  const moreItems = navigationItems.slice(3).filter(item => canNavigate(user, item.href))

  useEffect(() => {
    const desktop = window.matchMedia('(min-width: 64rem)')
    const closeOnDesktop = (event: MediaQueryListEvent) => {
      if (event.matches) setExpanded(false)
    }
    desktop.addEventListener('change', closeOnDesktop)
    return () => desktop.removeEventListener('change', closeOnDesktop)
  }, [])

  return (
    <nav aria-label={t('navigation.mobile')} className="relative shrink-0 border-t bg-card lg:hidden">
      <div className="mx-auto grid w-full max-w-md grid-cols-4 gap-1 px-2 py-2 pb-[max(0.5rem,env(safe-area-inset-bottom))]">
        {primaryItems.map(item => <NavigationItemView key={item.href} item={item} compact />)}
        <BottomSheet title={t('common.more')} open={expanded} onOpenChange={setExpanded}
          trigger={
            <Button variant="ghost" className="h-auto min-h-11 min-w-0 flex-col gap-1 px-0.5 py-2 text-[10px] min-[400px]:text-xs">
              <Ellipsis className="size-5" />
              {t('common.more')}
            </Button>
          }>
          <div className="flex flex-col gap-1">
            {moreItems.map(item => <NavigationItemView key={item.href} item={item} />)}
          </div>
        </BottomSheet>
      </div>
    </nav>
  )
}