import { useTranslation } from 'react-i18next'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function useStorageSize() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  return (value: number | string | null | undefined) => {
    if (value == null) return t('monitoring.unavailable')
    const bytes = Number(value)
    const power = bytes >= 1024 ** 3 ? 3 : bytes >= 1024 ** 2 ? 2 : bytes >= 1024 ? 1 : 0
    const unit = (['bytes', 'kib', 'mib', 'gib'] as const)[power]
    return t(`monitoring.${unit}`, { value: formatNumber(bytes / 1024 ** power, language, { maximumFractionDigits: 1 }) })
  }
}
