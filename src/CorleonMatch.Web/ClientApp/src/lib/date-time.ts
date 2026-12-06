import moment from 'moment'
import jalaliMoment from 'moment-jalaali'
import type { AppLanguage } from '@/localization/i18n'

jalaliMoment.loadPersian({ dialect: 'persian-modern', usePersianDigits: true })
jalaliMoment.locale('en')

type DateTimeValue = string | number | Date
type DateTimeStyle = 'date' | 'shortDate' | 'time' | 'dateTime'

const formats = {
  en: { date: 'ddd, MMM D, YYYY', shortDate: 'YYYY/MM/DD', time: 'HH:mm', dateTime: 'YYYY/MM/DD HH:mm' },
  fa: { date: 'dddd jD jMMMM jYYYY', shortDate: 'jYYYY/jMM/jDD', time: 'HH:mm', dateTime: 'jYYYY/jMM/jDD HH:mm' },
} as const

export function formatDateTime(value: DateTimeValue, language: AppLanguage, style: DateTimeStyle = 'date'): string {
  const date = typeof value === 'string' ? moment(value, moment.ISO_8601, true) : moment(value)
  if (!date.isValid()) return '—'
  return jalaliMoment(date.valueOf()).locale(language).format(formats[language][style])
}
