import { ArrowRight, CalendarDays, Map, Trophy, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Progress } from '@/components/ui/progress'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { TournamentPreview } from './tournament-preview-data'
import { useGetTournamentResults } from '@/api/generated/tournament-results/tournament-results'
import { tournamentWinner } from './tournament-result-data'

export function TournamentCard({ tournament }: { tournament: TournamentPreview }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const { status, name, players, capacity, maps } = tournament
  const query = useGetTournamentResults(tournament.id, { query: {
    enabled: status === 'ongoing' || status === 'completed' || status === 'aborted',
    refetchInterval: status === 'ongoing' ? 5000 : false,
  } })
  const completedMatches = query.data?.maps.filter(map => map.completed).length ?? tournament.completedMatches
  const resultWinner = query.data ? tournamentWinner(query.data.maps) : null
  const winner = resultWinner === 'Draw' ? t('matchResults.draw') : resultWinner ? t(resultWinner === 'Alpha' ? 'operations.alpha' : 'operations.bravo') : tournament.winner
  const upcoming = status === 'upcoming'
  const progress = upcoming ? players / capacity * 100 : completedMatches / maps.length * 100
  const statusClass = status === 'upcoming' ? 'bg-primary text-primary-foreground' : status === 'ongoing' ? 'bg-emerald-500/20 text-emerald-300' : 'bg-muted text-muted-foreground'
  const number = (value: number) => formatNumber(value, language)

  return (
    <Card className="min-w-0 gap-0 overflow-hidden border py-0 ring-0">
      <div className="relative isolate h-36 overflow-hidden bg-muted">
        <img src={tournament.image} alt="" className="absolute inset-0 size-full object-cover object-[center_40%]" />
        <div className="absolute inset-0 bg-linear-to-t from-background via-background/20 to-transparent" />
        <span className={'absolute start-3 top-3 rounded-md px-2 py-1 text-xs font-semibold ' + statusClass}>{t(`tournaments.${status}`)}{tournament.archived && ' · ' + t('tournaments.archived')}</span>
        <h2 dir="auto" className="absolute inset-x-3 bottom-3 text-start text-xl font-bold">{name}</h2>
      </div>
      <CardContent className="flex flex-1 flex-col gap-3 p-4">
        <div className="flex items-center gap-2 text-sm text-muted-foreground">
          <CalendarDays className="size-4 shrink-0 text-primary" />
          <span>{formatDateTime(tournament.date, language)} · {formatDateTime(tournament.date, language, 'time')}</span>
        </div>
        <div className="flex items-center gap-2 text-sm">
          {winner ? <Trophy className="size-4 shrink-0 text-primary" /> : <UsersRound className="size-4 shrink-0 text-primary" />}
          <span>{winner ? t('tournaments.winner', { name: winner }) : t('tournaments.playerCount', { current: number(players), capacity: number(capacity) })}</span>
        </div>
        <div className="flex flex-col gap-1.5">
          <div className="flex justify-between gap-2 text-xs text-muted-foreground">
            <span>{t(upcoming ? 'tournaments.registration' : 'tournaments.matchProgress')}</span>
            <span className="tabular-nums">{upcoming ? formatNumber(progress / 100, language, { style: 'percent' }) : !query.data && tournament.matchEvidenceAvailable === false && !tournament.mapProgressAvailable ? '—' : number(completedMatches) + ' / ' + number(maps.length)}</span>
          </div>
          <Progress value={progress} dir="ltr" className="rtl:-scale-x-100" aria-label={t(upcoming ? 'tournaments.registration' : 'tournaments.matchProgress')} />
        </div>
        <div className="mt-auto flex flex-wrap items-center gap-1.5 border-t pt-3">
          <Map className="size-4 text-muted-foreground" />
          {maps.map(map => <span key={map} className="rounded border bg-muted/40 px-1.5 py-0.5 text-xs">{map}</span>)}
        </div>
        <Button asChild variant="outline" className="w-full justify-between">
          <Link to={'/tournaments/' + tournament.id}>{t(status === 'completed' ? 'tournaments.viewResults' : 'tournaments.viewDetails')}<ArrowRight className="size-4 rtl:rotate-180" /></Link>
        </Button>
      </CardContent>
    </Card>
  )
}
