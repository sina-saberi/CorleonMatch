import { useTranslation } from 'react-i18next'
import { useState } from 'react'
import { Ellipsis, X } from 'lucide-react'
import { navigationItems } from '@/constants/navigation'
import { NavigationItemView } from '@/components/molecules/navigation-item'
import { Button } from '@/components/ui/button'

export function MobileNavigation() {
  const { t } = useTranslation()
  const [expanded, setExpanded] = useState(false)
  const primaryItems = navigationItems.slice(0, 4)
  const moreItems = navigationItems.slice(4)

  return (
    <nav aria-label={t('navigation.mobile')} className="relative shrink-0 border-t bg-card lg:hidden">
      {expanded && (
        <div id="mobile-more-navigation" className="absolute inset-x-0 bottom-full z-20 flex flex-col gap-1 border-t bg-card p-3 shadow-lg">
          {moreItems.map(item => <NavigationItemView key={item.href} item={item} />)}
        </div>
      )}
      <div className="grid grid-cols-5 gap-1 px-2 py-2 pb-[max(0.5rem,env(safe-area-inset-bottom))]">
        {primaryItems.map(item => <NavigationItemView key={item.href} item={item} compact />)}
        <Button variant="ghost" className="h-auto min-h-11 flex-col gap-1 px-1 py-2 text-xs" aria-expanded={expanded} aria-controls={expanded ? 'mobile-more-navigation' : undefined} onClick={() => setExpanded(value => !value)}>
          {expanded ? <X className="size-5" /> : <Ellipsis className="size-5" />}
          {t('common.more')}
        </Button>
      </div>
    </nav>
  )
}
