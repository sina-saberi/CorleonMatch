import { Timer, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Progress } from '@/components/ui/progress'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { ReplayObjectiveState } from './engine/bomb-state'
import { ReplayWeapon } from './replay-weapon'

export function ReplayBombCountdown({ state }: { state: ReplayObjectiveState }) {
  const { t, i18n } = useTranslation()
  const remaining = state.bombRemaining === undefined ? '—' : formatNumber(Math.ceil(state.bombRemaining), resolveLanguage(i18n.resolvedLanguage))
  return <div aria-live="off" className="flex w-max max-w-full flex-wrap items-center gap-2 rounded-md border border-primary/25 bg-background/90 px-3 py-2 text-xs shadow-sm">
    <ReplayWeapon weapon="c4" />
    <span className="font-semibold text-primary">{t('demoPlayer.bombActions.planted')}</span>
    <Timer aria-hidden="true" className="size-4 shrink-0 text-primary" />
    <span role="timer" className="tabular-nums text-foreground">{t('demoPlayer.bombExplodesIn', { seconds: remaining })}</span>
  </div>
}

export function ReplayDefuseProgress({ defuse }: { defuse: NonNullable<ReplayObjectiveState['defuse']> }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  return <div className="absolute inset-x-0 bottom-1/4 flex justify-center px-4">
    <div className="flex w-64 max-w-full flex-col gap-2 rounded-md border border-primary/25 bg-background/90 px-3 py-2 text-xs shadow-sm">
      <div className="flex items-center gap-2">
        <ShieldCheck aria-hidden="true" className="size-4 shrink-0 text-primary" />
        <span className="font-semibold">{t('demoPlayer.defusingBomb')}</span>
        {defuse.remaining !== undefined && <span role="timer" className="ms-auto tabular-nums text-muted-foreground">
          {t('demoPlayer.secondsRemaining', { seconds: formatNumber(Math.max(0, defuse.remaining), language, { minimumFractionDigits: 1, maximumFractionDigits: 1 }) })}
        </span>}
      </div>
      <Progress value={defuse.progress === undefined ? null : defuse.progress * 100} dir="ltr"
        className="rtl:-scale-x-100" aria-label={t('demoPlayer.defusingBomb')} />
    </div>
  </div>
}
