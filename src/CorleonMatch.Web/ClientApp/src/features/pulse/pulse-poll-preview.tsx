import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { PulseAnswer } from './pulse-data'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function PulsePollPreview({ answers, value, onChange, disabled = false, showResults = false }: { answers: PulseAnswer[]; value?: string | null; onChange?: (answerId: string) => void; disabled?: boolean; showResults?: boolean }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const total = answers.reduce((sum, answer) => sum + Number(answer.votes), 0)
  const [localSelected, setLocalSelected] = useState<string | null>(null)
  const selected = value === undefined ? localSelected : value
  const groupName = useId()
  return <fieldset disabled={disabled} className="grid gap-2 disabled:opacity-60">
    <legend className="mb-3 text-sm font-medium">{t('pulse.selectAnswer')}</legend>
    {answers.map(answer => <label key={answer.id} className="flex cursor-pointer items-center gap-3 rounded-lg border p-3 text-sm has-checked:border-primary/50 has-checked:bg-primary/5 has-disabled:cursor-default focus-within:ring-2 focus-within:ring-ring">
      <input type="radio" name={groupName} value={answer.id} checked={selected === answer.id} onChange={() => { setLocalSelected(answer.id); onChange?.(answer.id) }} className="size-4 shrink-0 accent-primary" />
      <span className="min-w-0 flex-1"><bdi className="wrap-break-word">{answer.text}</bdi>{showResults && <span className="mt-2 grid gap-1"><span className="text-xs text-muted-foreground tabular-nums">{t('pulse.optionResult', { countText: formatNumber(Number(answer.votes), language), percent: formatNumber(total ? Number(answer.votes) / total : 0, language, { style: 'percent', maximumFractionDigits: 1 }) })}</span><progress aria-label={answer.text} value={Number(answer.votes)} max={Math.max(1, total)} className="h-1.5 w-full appearance-none overflow-hidden rounded-full bg-muted [&::-webkit-progress-bar]:bg-muted [&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary" /></span>}</span>
    </label>)}
  </fieldset>
}
