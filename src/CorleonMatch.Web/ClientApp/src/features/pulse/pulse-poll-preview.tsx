import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { PulseAnswer } from './pulse-preview-store'

export function PulsePollPreview({ answers, value, onChange, disabled = false }: { answers: PulseAnswer[]; value?: string | null; onChange?: (answerId: string) => void; disabled?: boolean }) {
  const { t } = useTranslation()
  const [localSelected, setLocalSelected] = useState<string | null>(null)
  const selected = value === undefined ? localSelected : value
  const groupName = useId()
  return <fieldset disabled={disabled} className="grid gap-2 disabled:opacity-60">
    <legend className="mb-3 text-sm font-medium">{t('pulse.selectAnswer')}</legend>
    {answers.map(answer => <label key={answer.id} className="flex cursor-pointer items-center gap-3 rounded-lg border p-3 text-sm has-checked:border-primary/50 has-checked:bg-primary/5 has-disabled:cursor-default focus-within:ring-2 focus-within:ring-ring">
      <input type="radio" name={groupName} value={answer.id} checked={selected === answer.id} onChange={() => { setLocalSelected(answer.id); onChange?.(answer.id) }} className="size-4 shrink-0 accent-primary" />
      <bdi className="min-w-0 wrap-break-word">{answer.text}</bdi>
    </label>)}
  </fieldset>
}
