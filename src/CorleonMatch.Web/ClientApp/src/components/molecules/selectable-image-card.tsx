import type { ReactNode } from 'react'
import { Check, Map } from 'lucide-react'
import { cn } from '@/lib/utils'

type Props = { title: string; image?: string; selected: boolean; onClick: () => void; children?: ReactNode }

export function SelectableImageCard({ title, image, selected, onClick, children }: Props) {
  return <button type="button" aria-pressed={selected} onClick={onClick} className={cn('relative flex min-w-0 flex-col overflow-hidden rounded-lg border bg-background/40 text-start transition-colors focus-visible:ring-2 focus-visible:ring-ring', selected ? 'border-primary ring-1 ring-primary' : 'border-border hover:border-muted-foreground')}>
    <div className="relative flex h-24 w-full items-center justify-center overflow-hidden bg-muted">
      {image ? <img src={image} alt="" className="size-full object-cover" /> : <Map className="size-8 text-muted-foreground" />}
      {selected && <span className="absolute end-2 top-2 grid size-6 place-items-center rounded-full bg-primary text-primary-foreground"><Check className="size-4" /></span>}
    </div>
    <div className="flex w-full items-center justify-between gap-2 p-2"><span className="font-medium">{title}</span>{children}</div>
  </button>
}
