import { useTranslation } from 'react-i18next'
import { cn } from '@/lib/utils'

export function TeamBalanceSkeleton({ variant = 'tournament' }: { variant?: 'tournament' | 'casual' }) {
  const { t } = useTranslation()
  const casual = variant === 'casual'
  const block = 'rounded bg-muted motion-safe:animate-pulse'
  return <div role="status" aria-label={t('common.loading')} aria-busy="true" className={cn('flex min-w-0 flex-col', casual ? 'gap-2' : 'gap-3')}>
    <div aria-hidden="true" className="flex items-center justify-between gap-3">
      <span className={cn(block, casual ? 'h-4 w-12' : 'h-5 w-12')} />
      {casual && <span className={cn(block, 'h-4 w-32')} />}
      <span className={cn(block, casual ? 'h-4 w-12' : 'h-5 w-12')} />
    </div>
    <div aria-hidden="true" className={cn(block, 'h-2 w-full rounded-full')} />
    <div aria-hidden="true" className="flex items-center justify-between gap-3">
      <span className={cn(block, casual ? 'h-5 w-12' : 'h-4 w-8')} />
      {!casual && <span className={cn(block, 'h-4 w-32')} />}
      <span className={cn(block, casual ? 'h-5 w-12' : 'h-4 w-8')} />
    </div>
  </div>
}
