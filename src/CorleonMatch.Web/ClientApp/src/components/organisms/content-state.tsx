import type { ReactNode } from 'react'
import { Crosshair, RotateCw, Wrench } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { assets, weaponAssets } from '@/constants/assets'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/utils'

type Props = {
  mode?: 'empty' | 'error' | 'loading'
  message?: string
  page?: boolean
  action?: ReactNode
  onRetry?: () => void
  className?: string
  illustration?: ReactNode
}

export function ContentState({ mode = 'empty', message, page = false, action, onRetry, className, illustration }: Props) {
  const { t } = useTranslation()
  if (mode === 'loading' && !page) return <div role="status" aria-label={message ?? t('common.loading')} aria-busy="true" className={cn('w-full space-y-4 rounded-xl border bg-card p-5', className)}>
    <span className="sr-only">{message ?? t('common.loading')}</span>
    <div className="h-5 w-1/3 rounded bg-muted motion-safe:animate-pulse" />
    <div className="grid grid-cols-3 gap-3">{[0, 1, 2].map(key => <div key={key} className="h-20 rounded-lg bg-muted motion-safe:animate-pulse" />)}</div>
    <div className="space-y-3">{[0, 1, 2].map(key => <div key={key} className="h-4 rounded bg-muted motion-safe:animate-pulse" />)}</div>
  </div>
  return <div role={mode === 'error' ? 'alert' : 'status'} aria-busy={mode === 'loading'} className={cn('flex w-full flex-col items-center justify-center gap-4 rounded-xl border bg-card p-6 text-center', page ? 'min-h-80 sm:p-12' : 'min-h-44', className)}>
    <div aria-hidden="true" className="relative flex h-24 w-56 items-center justify-center">
      {illustration ?? <>
      <div className="absolute size-24 rounded-full border border-dashed border-primary/25 bg-primary/5" />
      {mode === 'loading' ? <Crosshair className="relative size-14 text-primary motion-safe:animate-spin" /> : mode === 'error' ? <>
        <div className="flex w-48 items-center opacity-50">
          <div className="w-1/2 -translate-y-1 -rotate-12 overflow-hidden"><img src={weaponAssets.ak47} alt="" className="h-12 w-48 max-w-none object-contain brightness-0 invert" /></div>
          <div className="w-1/2 translate-y-2 rotate-12 overflow-hidden"><img src={weaponAssets.ak47} alt="" className="h-12 w-48 max-w-none -translate-x-1/2 object-contain brightness-0 invert" /></div>
        </div>
        <Wrench className="absolute bottom-0 end-6 size-6 text-primary" />
      </> : <img src={assets.emptyGlock} alt="" className="relative h-full w-40 object-contain" />}
      </>}
    </div>
    <p className="max-w-md text-sm font-medium text-muted-foreground">{message ?? t(mode === 'loading' ? 'common.loading' : mode === 'error' ? 'common.connectionError' : 'states.empty')}</p>
    {onRetry && <Button variant="outline" onClick={onRetry}><RotateCw className="size-4" />{t('common.retry')}</Button>}
    {action}
  </div>
}
