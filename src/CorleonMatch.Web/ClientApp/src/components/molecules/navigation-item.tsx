import { useTranslation } from 'react-i18next'
import { NavLink } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/utils'
import type { NavigationItem } from '@/constants/navigation'

type NavigationItemProps = {
  item: NavigationItem
  compact?: boolean
}

export function NavigationItemView({ item, compact = false }: NavigationItemProps) {
  const { t } = useTranslation()
  const label = t(item.label)
  const Icon = item.icon
  const classes = cn(
    'h-auto min-h-11 gap-3 rounded-lg px-3 py-3 text-sm',
    compact ? 'min-w-0 flex-col gap-1 px-0.5 py-2 text-[10px] min-[400px]:text-xs' : 'w-full justify-start',
  )
  const content = <><Icon className="size-5 shrink-0" aria-hidden="true" /><span className={cn("truncate", compact && "max-w-full")}>{label}</span></>

  if (!item.available) {
    return <Button variant="ghost" className={cn(classes, 'text-sidebar-foreground')} disabled title={t('common.comingSoon', { name: label })}>{content}</Button>
  }

  return (
    <Button asChild variant="ghost" className={cn(classes, 'text-sidebar-foreground aria-[current=page]:bg-primary/15 aria-[current=page]:text-primary aria-[current=page]:ring-1 aria-[current=page]:ring-primary/30 aria-[current=page]:hover:text-primary-hover aria-[current=page]:hover:bg-primary/25 aria-[current=page]:hover:ring-primary/40')}>
      <NavLink to={item.href} end={item.href === '/'}>{content}</NavLink>
    </Button>
  )
}
