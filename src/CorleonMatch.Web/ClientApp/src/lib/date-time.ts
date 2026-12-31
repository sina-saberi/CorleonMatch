import moment from 'moment'
import jalaliMoment from 'moment-jalaali'
import type { AppLanguage } from '@/localization/i18n'

jalaliMoment.loadPersian({ dialect: 'persian-modern', usePersianDigits: true })
jalaliMoment.locale('en')

type DateTimeValue = string | number | Date
type DateTimeStyle = 'date' | 'shortDate' | 'time' | 'dateTime'

export function currentLocalDateTimeInput(): { date: string; time: string } {
  const now = moment().locale('en')
  return { date: now.format('YYYY-MM-DD'), time: now.format('HH:mm') }
}

export function localInputToUtcParts(date: string, time: string): { date: string; time: string } | undefined {
  const value = moment(`${date}T${time}`, moment.ISO_8601, true)
  if (!date || !time || !value.isValid()) return undefined
  value.utc()
  return { date: value.format('YYYY-MM-DD'), time: value.format('HH:mm:ss') }
}

export function utcPartsToLocalInput(date?: string | null, time?: string | null): { date: string; time: string } {
  const value = date && time ? moment.utc(`${date}T${time}Z`, moment.ISO_8601, true).local().locale('en') : null
  return value?.isValid() ? { date: value.format('YYYY-MM-DD'), time: value.format('HH:mm') } : { date: '', time: '' }
}

const formats = {
  en: { date: 'ddd, jMMMM jD, jYYYY', shortDate: 'jYYYY/jMM/jDD', time: 'HH:mm', dateTime: 'jYYYY/jMM/jDD HH:mm' },
  fa: { date: 'dddd jD jMMMM jYYYY', shortDate: 'jYYYY/jMM/jDD', time: 'HH:mm', dateTime: 'jYYYY/jMM/jDD HH:mm' },
} as const

export function formatDateTime(value: DateTimeValue, language: AppLanguage, style: DateTimeStyle = 'date'): string {
  const date = typeof value === 'string' ? moment(value, moment.ISO_8601, true) : moment(value)
  if (!date.isValid()) return '—'
  return jalaliMoment(date.valueOf()).locale(language).format(formats[language][style])
}

export function withinReportPeriod(value: string, period: 'thisMonth'|'lastMonth'|'allTime'|'custom',
  from: string, to: string, language: AppLanguage): boolean {
  if (period === 'allTime') return true
  const parsed = moment(value, moment.ISO_8601, true)
  if (!parsed.isValid()) return false
  const date = jalaliMoment(parsed.valueOf()).locale(language)
  const now = jalaliMoment().locale(language)
  const month = now.clone()
  month.jDate(1).startOf('day')

  const previous = month.clone()
  previous.jMonth(previous.jMonth()-1)

  if (period === 'thisMonth') return date.isSameOrAfter(month) && date.isSameOrBefore(now)
  if (period === 'lastMonth') return date.isSameOrAfter(previous) && date.isBefore(month)
  const first = jalaliMoment(from, 'YYYY-MM-DD', true).locale(language).startOf('day')
  const last = jalaliMoment(to, 'YYYY-MM-DD', true).locale(language).endOf('day')
  return first.isValid() && last.isValid() && date.isSameOrAfter(first) && date.isSameOrBefore(last)
}

export function recentEvidenceDay(value: string, days: number): string | null {
  const date = moment(value, moment.ISO_8601, true)
  const now = moment()
  if (!date.isValid() || date.isBefore(now.clone().subtract(days-1, 'days').startOf('day')) || date.isAfter(now)) return null
  return date.locale('en').format('YYYY-MM-DD')
}

export function utcDayBoundary(value: string, nextDay = false): { date: string; time: string } | undefined {
  const day = moment(value, 'YYYY-MM-DD', 'en', true)
  if (!day.isValid()) return undefined
  const boundary = day.startOf('day')
  if (nextDay) boundary.add(1, 'day')
  boundary.utc()
  return { date: boundary.format('YYYY-MM-DD'), time: boundary.format('HH:mm:ss') }
}

export function hasUtcDeadlinePassed(date: string, time: string, now: number): boolean {
  const deadline = moment.utc(`${date}T${time}Z`, moment.ISO_8601, true)
  return !deadline.isValid() || now >= deadline.valueOf()
}
