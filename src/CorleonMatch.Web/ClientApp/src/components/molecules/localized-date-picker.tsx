import { useState } from 'react'
import moment from 'moment-jalaali'
import { CalendarDays, ChevronLeft, ChevronRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { resolveLanguage } from '@/localization/i18n'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { cn } from '@/lib/utils'

type Props = { id?: string; value: string; onChange: (value: string) => void; onBlur?: () => void; invalid?: boolean; min?: string; describedBy?: string }

export function LocalizedDatePicker({ id, value, onChange, onBlur, invalid, min, describedBy }: Props) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const persian = language === 'fa'
  const [open, setOpen] = useState(false)
  const [anchor, setAnchor] = useState(value || moment().format('YYYY-MM-DD'))
  const month = moment(anchor, 'YYYY-MM-DD').locale(language)
  if (persian) month.jDate(1).startOf('day')
  else month.startOf('month')
  const firstWeekday = persian ? 6 : 0
  const offset = (month.day() - firstWeekday + 7) % 7
  const days = Array.from({ length: 42 }, (_, index) => month.clone().add(index - offset, 'days'))
  const weekdays = Array.from({ length: 7 }, (_, index) => moment().locale(language).day((firstWeekday + index) % 7).format('dd'))
  const iso = (day: moment.Moment) => day.clone().locale('en').format('YYYY-MM-DD')
  function move(delta: number) {
    const next = month.clone()
    if (persian) next.jMonth(next.jMonth() + delta)
    else next.add(delta, 'month')
    setAnchor(iso(next))
  }
  return (
    <Popover open={open} onOpenChange={next => { if (next) setAnchor(value || moment().locale('en').format('YYYY-MM-DD')); else onBlur?.(); setOpen(next) }}>
      <PopoverTrigger asChild>
        <Button id={id} type="button" variant="outline" className="h-9 w-full justify-start font-normal" aria-invalid={invalid} aria-describedby={describedBy}>
          <CalendarDays className="text-muted-foreground" />{value ? formatDateTime(value, language) : t('form.pickDate')}
        </Button>
      </PopoverTrigger>
      <PopoverContent align="start" className="dark w-72 p-3" dir={persian ? 'rtl' : 'ltr'}>
        <div className="mb-3 flex items-center justify-between">
          <Button type="button" size="icon-sm" variant="ghost" onClick={() => move(-1)} aria-label={t('form.previousMonth')}><ChevronLeft className="rtl:rotate-180" /></Button>
          <span className="font-semibold">{month.format(persian ? 'jMMMM jYYYY' : 'MMMM YYYY')}</span>
          <Button type="button" size="icon-sm" variant="ghost" onClick={() => move(1)} aria-label={t('form.nextMonth')}><ChevronRight className="rtl:rotate-180" /></Button>
        </div>
        <div className="grid grid-cols-7 gap-1 text-center">
          {weekdays.map((day, index) => <span key={index} className="py-1 text-xs text-muted-foreground">{day}</span>)}
          {days.map(day => {
            const date = iso(day)
            const inMonth = persian ? day.jMonth() === month.jMonth() : day.month() === month.month()
            return <Button key={date} type="button" variant={date === value ? 'default' : 'ghost'} size="icon-sm" className={cn('w-full tabular-nums', !inMonth && date !== value && 'text-muted-foreground/50')} disabled={!!min && date < min} aria-pressed={date === value} aria-label={formatDateTime(date, language)} onClick={() => { onChange(date); setOpen(false); onBlur?.() }}>{formatNumber(persian ? day.jDate() : day.date(), language)}</Button>
          })}
        </div>
      </PopoverContent>
    </Popover>
  )
}
