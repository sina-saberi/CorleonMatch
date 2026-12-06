import { Input } from '@/components/ui/input'
import { useTranslation } from 'react-i18next'
import { resolveLanguage } from '@/localization/i18n'

type Props = { id: string; value: number; onChange: (value: number) => void; onBlur?: () => void; invalid?: boolean; describedBy?: string }

export function NumericInput({ id, value, onChange, onBlur, invalid, describedBy }: Props) {
  const { i18n } = useTranslation()
  const display = Number.isFinite(value) ? String(value) : ''
  const localized = resolveLanguage(i18n.resolvedLanguage) === 'fa' ? display.replace(/[0-9]/g, d => String.fromCharCode(1776 + Number(d))) : display
  return <Input id={id} inputMode="numeric" className="h-9 tabular-nums" value={localized} aria-invalid={invalid} aria-describedby={describedBy} onBlur={onBlur} onChange={event => {
    const text = event.target.value.replace(/[۰-۹]/g, d => String(d.charCodeAt(0) - 1776)).replace(/[٠-٩]/g, d => String(d.charCodeAt(0) - 1632))
    if (/^[0-9]*$/.test(text)) onChange(text === '' ? NaN : Number(text))
  }} />
}
