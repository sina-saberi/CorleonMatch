import { CalendarDays, Clock, Map, ShieldBan, Swords, Target, Trophy, UsersRound } from 'lucide-react'
import { useFormContext, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { resolveLanguage } from '@/localization/i18n'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import type { TournamentCreateValues } from './tournament-create-schema'

export function TournamentCreateSummary() {
  const { t, i18n } = useTranslation()
  const { control } = useFormContext<TournamentCreateValues>()
  const values = useWatch({ control })
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value?: number) => value !== undefined && Number.isFinite(value) ? formatNumber(value, language) : '—'
  const rows = [
    { icon: CalendarDays, label: t('createTournament.date'), value: values.date ? formatDateTime(values.date, language, 'shortDate') : '—' },
    { icon: Clock, label: t('createTournament.time'), value: values.time?.replace(/[0-9]/g, digit => number(Number(digit))) || '—' },
    { icon: UsersRound, label: t('createTournament.capacity'), value: number(values.capacity) },
    { icon: Map, label: t('createTournament.mapSelection'), value: number(values.maps?.length) },
    { icon: Swords, label: t('createTournament.rounds'), value: number(values.rounds) },
    { icon: Target, label: t('createTournament.totalRounds'), value: number((values.maps?.length ?? 0) * (values.rounds ?? 0)) },
    { icon: ShieldBan, label: t('createTournament.weaponRestrictions'), value: number(values.restrictedWeapons?.length) },
  ]
  return <Card className="self-start border ring-0 xl:sticky xl:top-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><Trophy className="size-5 text-primary" />{t('createTournament.summary')}</CardTitle></CardHeader>
    <CardContent className="flex flex-col gap-3">
      {rows.map(({ icon: Icon, label, value }) => <div key={label} className="flex items-center gap-2 text-sm"><Icon className="size-4 shrink-0 text-primary" /><span className="flex-1 text-muted-foreground">{label}</span><span className="font-medium tabular-nums">{value}</span></div>)}
      <div className="flex flex-col gap-2 border-t pt-3"><Button type="submit" size="lg"><Trophy />{t('tournaments.create')}</Button><Button asChild variant="outline"><Link to="/tournaments">{t('createTournament.cancel')}</Link></Button></div>
    </CardContent>
  </Card>
}
