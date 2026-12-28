import type { ReactNode } from 'react'
import { MatchArtwork } from '@/components/molecules/match-artwork'

type Props = { image?: string; title: string; status: ReactNode; actions?: ReactNode; children: ReactNode }

export function MatchDetailsHeader({ image, title, status, actions, children }: Props) {
  return <section className="relative isolate flex min-w-0 2xl:col-span-3 min-h-44 flex-col justify-end gap-3 overflow-hidden rounded-xl border bg-card p-4 sm:min-h-52 sm:p-6">
    <MatchArtwork image={image} />
    {actions && <div className="mb-auto flex flex-wrap items-center justify-end gap-2">{actions}</div>}
    <span className="w-fit rounded-md bg-primary px-2 py-1 text-xs font-semibold text-primary-foreground">{status}</span>
    <h1 className="text-start text-2xl font-bold sm:text-3xl"><bdi dir="auto">{title}</bdi></h1>
    <div className="flex flex-wrap gap-x-4 gap-y-2 text-sm text-muted-foreground">{children}</div>
  </section>
}
