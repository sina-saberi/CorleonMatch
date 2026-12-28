import type { ReactNode } from 'react'
import { Map, Play } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { cn } from '@/lib/utils'

export type MatchMapItem = {
  id: string
  name: string
  image?: string
  active?: boolean
  score?: string | null
  state?: string | null
  succeeded?: boolean
  actionLabel?: string
  actionDisabled?: boolean
  onAction?: () => void
  onPlay?: () => void
}

export function MatchMapOrder({ maps, help, message }: { maps: MatchMapItem[]; help?: ReactNode; message?: ReactNode }) {
  const { t, i18n } = useTranslation()
  return <Card className="border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><Map className="size-4 text-primary" />{t('tournaments.maps')}{help}</CardTitle></CardHeader>
    <CardContent className="flex flex-col gap-2">
      {maps.map((map, index) => <div key={map.id} className={cn('flex items-center gap-3 rounded-lg border p-2', map.active ? 'border-primary bg-primary/10' : 'bg-background/30')}>
        <span className="w-5 text-center font-semibold text-primary">{formatNumber(index + 1, resolveLanguage(i18n.resolvedLanguage))}</span>
        {map.image ? <img src={map.image} alt="" className="h-12 w-20 shrink-0 rounded object-cover" /> : <div className="grid h-12 w-20 shrink-0 place-items-center rounded bg-muted"><Map className="size-5 text-muted-foreground" /></div>}
        <div className="min-w-0 flex-1"><p className="font-medium">{map.name}</p>{map.score && <p className="text-xs font-medium tabular-nums">{map.score}</p>}</div>
        {map.onPlay && <Button type="button" size="icon-sm" variant="outline" onClick={map.onPlay} title={t('demoPlayer.play')} aria-label={`${t('demoPlayer.play')} ${map.name}`}><Play aria-hidden="true" /></Button>}
        {map.state && <button type="button" disabled={!map.onAction || map.actionDisabled} onClick={map.onAction} title={map.actionLabel}
          className={cn('shrink-0 rounded-md px-2 py-1 text-xs font-medium', map.active ? 'bg-primary text-primary-foreground' : map.succeeded ? 'bg-emerald-500/15 text-emerald-400' : 'bg-muted text-muted-foreground')}>{map.state}</button>}
      </div>)}
      {message}
    </CardContent>
  </Card>
}
