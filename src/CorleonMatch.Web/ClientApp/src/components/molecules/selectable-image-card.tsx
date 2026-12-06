import type { ReactNode } from 'react'
import { Check, Map } from 'lucide-react'
import { cn } from '@/lib/utils'

type Props = { title: string; image?: string; selected: boolean; disabled?: boolean; onClick: () => void; children?: ReactNode }

export function SelectableImageCard({ title, image, selected, disabled, onClick, children }: Props) {
  return <button type="button" disabled={disabled} aria-pressed={selected} onClick={onClick} className={cn('relative flex h-full w-full min-w-0 flex-col overflow-hidden rounded-lg border bg-background/40 text-start transition-colors focus-visible:ring-2 focus-visible:ring-ring', selected ? 'border-primary ring-1 ring-primary' : 'border-border hover:border-muted-foreground')}>
    <div className="relative flex h-24 w-full shrink-0 items-center justify-center overflow-hidden bg-muted">
      {image ? <img src={image} alt="" className="absolute inset-0 size-full object-cover" /> : <Map className="size-8 text-muted-foreground" />}
      {selected && <span className="absolute end-2 top-2 grid size-6 place-items-center rounded-full bg-primary text-primary-foreground"><Check className="size-4" /></span>}
    </div>
    <div className="flex min-h-10 w-full min-w-0 flex-1 items-center justify-between gap-2 p-2"><span className="truncate font-medium">{title}</span>{children}</div>
  </button>
}
