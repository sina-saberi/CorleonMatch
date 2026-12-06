import { ArrowLeft, CalendarDays, Map, Trophy, UsersRound } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { tournamentPreviews } from './tournament-preview-data'

export function TournamentDetailsPage() {
  const { id } = useParams()
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const tournament = tournamentPreviews.find(item => item.id === id)
  return (
    <div className="flex flex-col gap-4">
      <Button asChild variant="ghost" className="w-fit"><Link to="/tournaments"><ArrowLeft className="rtl:rotate-180" />{t('tournaments.back')}</Link></Button>
      {!tournament ? <Card className="p-6 border ring-0"><h1>{t('tournaments.notFound')}</h1></Card> : <>
        <section className="relative isolate flex min-h-40 flex-col justify-end gap-2 overflow-hidden rounded-xl border bg-card p-5">
          <img src={tournament.image} alt="" className="absolute inset-0 -z-10 size-full object-cover" />
          <div className="absolute inset-0 -z-10 bg-linear-to-t from-background via-background/70 to-background/20" />
          <span className="w-fit rounded bg-primary px-2 py-1 text-xs font-semibold text-primary-foreground">{t('tournaments.' + tournament.status as 'tournaments.upcoming' | 'tournaments.ongoing' | 'tournaments.completed')}</span>
          <h1 dir="auto" className="text-start text-2xl font-bold">{tournament.name}</h1>
          <span className="flex items-center gap-2 text-sm"><CalendarDays className="size-4 text-primary" />{formatDateTime(tournament.date, language, 'dateTime')}</span>
        </section>
        <p className="text-xs text-muted-foreground">{t('tournaments.previewData')}</p>
        <div className="grid gap-3 md:grid-cols-2">
          <Card className="border ring-0">
            <CardHeader><CardTitle className="flex items-center gap-2"><UsersRound className="size-4 text-primary" />{t('tournaments.overview')}</CardTitle></CardHeader>
            <CardContent className="flex flex-col gap-3">
              <p>{t('tournaments.playerCount', { current: formatNumber(tournament.players, language), capacity: formatNumber(tournament.capacity, language) })}</p>
              {tournament.winner && <p className="flex items-center gap-2"><Trophy className="size-4 text-primary" />{t('tournaments.winner', { name: tournament.winner })}</p>}
              <p>{t('tournaments.matchProgress')}: {formatNumber(tournament.completedMatches, language)} / {formatNumber(tournament.maps.length, language)}</p>
            </CardContent>
          </Card>
          <Card className="border ring-0">
            <CardHeader><CardTitle className="flex items-center gap-2"><Map className="size-4 text-primary" />{t('tournaments.maps')}</CardTitle></CardHeader>
            <CardContent className="flex flex-col gap-2">
              {tournament.maps.map((map, index) => <div key={map} className="flex items-center justify-between rounded-lg border p-2"><span>{formatNumber(index + 1, language)}. {map}</span><span className="text-xs text-muted-foreground">{t(index < tournament.completedMatches ? 'tournaments.completed' : 'tournaments.upcoming')}</span></div>)}
            </CardContent>
          </Card>
        </div>
      </>}
    </div>
  )
}
