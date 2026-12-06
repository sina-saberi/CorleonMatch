import type { ReactNode } from 'react'
import type { LucideIcon } from 'lucide-react'

export function PageHeader({ title, description, icon: Icon, action }: { title: string; description?: string; icon: LucideIcon; action?: ReactNode }) {
  return <header className="flex flex-wrap items-center justify-between gap-3">
    <div className="flex min-w-0 items-center gap-3">
      <div className="grid size-11 shrink-0 place-items-center rounded-xl border border-primary/25 bg-primary/10 text-primary"><Icon className="size-6" /></div>
      <div><h1 className="text-2xl font-bold">{title}</h1>{description && <p className="text-sm text-muted-foreground">{description}</p>}</div>
    </div>
    {action}
  </header>
}
