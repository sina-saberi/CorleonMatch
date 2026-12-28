import { Map } from 'lucide-react'
import { Card } from '@/components/ui/card'

type Props = { name: string; image?: string; status: string; score: string | null }

export function CasualMatchMapCard({ name, image, status, score }: Props) {
  return <Card className="relative isolate h-52 max-h-52 self-start justify-end gap-3 overflow-hidden border bg-muted p-4 ring-0">
    {image && <img src={image} alt="" className="absolute inset-0 -z-10 size-full object-cover" />}
    <div aria-hidden="true" className="absolute inset-0 -z-10 bg-linear-to-t from-background via-background/40 to-background/10" />
    <span className="w-fit rounded-md border bg-background/80 px-2 py-1 text-xs font-medium">{status}</span>
    <h2 className="flex items-center gap-2 text-xl font-semibold"><Map className="size-5 shrink-0 text-primary" />{name}</h2>
    {score && <p className="text-sm font-medium tabular-nums"><bdi dir="ltr">{score}</bdi></p>}
  </Card>
}
