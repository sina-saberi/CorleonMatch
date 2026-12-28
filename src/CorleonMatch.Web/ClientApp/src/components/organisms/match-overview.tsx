import type { ReactNode } from 'react'

export function MatchOverview({ maps, children }: { maps: ReactNode; children: ReactNode }) {
  return <div className="grid min-w-0 items-start gap-3 xl:items-stretch xl:grid-cols-[minmax(0,1fr)_minmax(0,2fr)]">
    {maps}
    {children}
  </div>
}
