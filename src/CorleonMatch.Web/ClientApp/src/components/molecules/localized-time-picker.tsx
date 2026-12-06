import { useTranslation } from 'react-i18next'
import { Clock } from 'lucide-react'
import { Input } from '@/components/ui/input'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

type Props = { id?: string; value: string; onChange: (value: string) => void; onBlur?: () => void; invalid?: boolean; describedBy?: string }

export function LocalizedTimePicker({ id, value, onChange, onBlur, invalid, describedBy }: Props) {
  const { i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const display = language === 'fa' ? value.replace(/[0-9]/g, digit => formatNumber(Number(digit), language)) : value
  return <div className="relative">
    <Clock className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
    <Input id={id} dir="ltr" className="h-9 ps-9 text-start tabular-nums rtl:pe-9 rtl:ps-3" value={display} placeholder="HH:mm" inputMode="numeric" maxLength={5} aria-invalid={invalid} aria-describedby={describedBy} onBlur={onBlur} onChange={event => onChange(event.target.value.replace(/[۰-۹]/g, digit => String(digit.charCodeAt(0) - 1776)).replace(/[٠-٩]/g, digit => String(digit.charCodeAt(0) - 1632)).replace(/[^0-9:]/g, '').slice(0, 5))} />
  </div>
}
