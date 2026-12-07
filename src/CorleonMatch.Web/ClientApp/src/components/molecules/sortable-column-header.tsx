import { ArrowDown, ArrowDownUp, ArrowUp } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/utils'

export function SortableColumnHeader({ label, direction, onSort, className }: { label: string; direction?: 'ascending' | 'descending'; onSort: () => void; className?: string }) {
  const Icon = direction === 'ascending' ? ArrowUp : direction === 'descending' ? ArrowDown : ArrowDownUp
  return <th scope="col" aria-sort={direction ?? 'none'} className={cn('p-1 text-start', className)}>
    <Button type="button" variant="ghost" size="sm" onClick={onSort} className={cn('gap-1.5 whitespace-nowrap', direction && 'text-primary')}>
      {label}<Icon aria-hidden="true" className="size-3.5"/>
    </Button>
  </th>
}
