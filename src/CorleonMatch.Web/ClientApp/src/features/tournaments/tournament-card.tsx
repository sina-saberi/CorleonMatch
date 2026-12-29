import { CalendarDays, Map, Trophy, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { MatchCard } from '@/components/organisms/match-card'
import { Progress } from '@/components/ui/progress'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { TournamentPreview } from './tournament-preview-data'

export function TournamentCard({ tournament }: { tournament: TournamentPreview }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const { status, name, players, capacity, maps } = tournament
  const completedMatches = tournament.completedMatches
  const winner = tournament.winner === 'Draw' ? t('matchResults.draw')
    : tournament.winner === 'Alpha' ? t('operations.alpha')
    : tournament.winner === 'Bravo' ? t('operations.bravo') : tournament.winner
  const upcoming = status === 'upcoming'
  const progress = upcoming ? players / capacity * 100 : completedMatches / maps.length * 100
  const statusClass = status === 'upcoming' ? 'bg-primary text-primary-foreground' : status === 'ongoing' ? 'bg-emerald-700 text-white' : 'bg-muted text-muted-foreground'
  const number = (value: number) => formatNumber(value, language)

  return (
    <MatchCard name={name} image={tournament.image} status={t(`tournaments.${status}`) + (tournament.archived ? ' · ' + t('tournaments.archived') : '')} statusClass={statusClass} href={'/tournaments/' + tournament.id} linkLabel={t(status === 'completed' ? 'tournaments.viewResults' : 'tournaments.viewDetails')}>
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
            <span className="tabular-nums">{upcoming ? formatNumber(progress / 100, language, { style: 'percent' }) : tournament.matchEvidenceAvailable === false && !tournament.mapProgressAvailable ? '—' : number(completedMatches) + ' / ' + number(maps.length)}</span>
          </div>
          <Progress value={progress} dir="ltr" className="rtl:-scale-x-100" aria-label={t(upcoming ? 'tournaments.registration' : 'tournaments.matchProgress')} />
        </div>
        <div className="mt-auto flex flex-wrap items-center gap-1.5 border-t pt-3">
          <Map className="size-4 text-muted-foreground" />
          {maps.map(map => <span key={map} className="rounded border bg-muted/40 px-1.5 py-0.5 text-xs">{map}</span>)}
        </div>
    </MatchCard>
  )
}
