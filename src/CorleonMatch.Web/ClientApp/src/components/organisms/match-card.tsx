import type { ReactNode } from 'react'
import { ArrowRight } from 'lucide-react'
import { Link } from 'react-router-dom'
import { Card, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { MatchArtwork } from '@/components/molecules/match-artwork'

type Props = { name: string; image?: string; status: string; statusClass?: string; href: string; linkLabel: string; children: ReactNode }

export function MatchCard({ name, image, status, statusClass = 'bg-muted text-muted-foreground', href, linkLabel, children }: Props) {
  return <Card className="min-w-0 gap-0 overflow-hidden border py-0 ring-0">
    <div className="relative isolate flex h-40 flex-col justify-between overflow-hidden p-3">
      <MatchArtwork image={image} variant="card" />
      <span className={'w-fit rounded-md px-2 py-1 text-xs font-semibold ' + statusClass}>{status}</span>
      <h2 dir="auto" className="text-start text-xl font-bold"><Link to={href} className="hover:text-primary focus-visible:underline">{name}</Link></h2>
    </div>
    <CardContent className="flex flex-1 flex-col gap-3 p-4">
      {children}
      <Button asChild variant="outline" className="mt-auto w-full justify-between"><Link to={href}>{linkLabel}<ArrowRight className="size-4 rtl:rotate-180" /></Link></Button>
    </CardContent>
  </Card>
}
