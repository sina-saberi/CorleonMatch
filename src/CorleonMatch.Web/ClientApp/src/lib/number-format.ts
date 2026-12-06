import type { AppLanguage } from '@/localization/i18n'

const locales: Record<AppLanguage, string> = {
  en: 'en-US-u-nu-latn',
  fa: 'fa-IR-u-nu-arabext',
}

export function formatNumber(
  value: number | bigint,
  language: AppLanguage,
  options?: Intl.NumberFormatOptions,
): string {
  return new Intl.NumberFormat(locales[language], options).format(value)
}