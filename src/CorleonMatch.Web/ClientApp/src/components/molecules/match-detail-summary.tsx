import type { LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'
import { Card } from '@/components/ui/card'

type Item = { icon: LucideIcon; title: string; value: ReactNode }

export function MatchDetailSummary({ items }: { items: Item[] }) {
  return <div className="grid grid-cols-3 gap-2 sm:gap-3">
    {items.map(({ icon: Icon, title, value }) => <Card key={title} className="min-w-0 gap-2 border p-3 ring-0">
      <div className="flex items-center gap-1.5 text-xs text-muted-foreground"><Icon className="size-4 shrink-0 text-primary" /><span>{title}</span></div>
      <strong className="break-words text-lg tabular-nums sm:text-2xl">{value}</strong>
    </Card>)}
  </div>
}
