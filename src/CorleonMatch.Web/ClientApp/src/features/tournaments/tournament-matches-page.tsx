import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { useTournamentDetails } from './tournament-details-context'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from './tournament-catalog'
import { Progress } from '@/components/ui/progress'

export function TournamentMatchesPage() {
  const { t, i18n } = useTranslation()
  const { tournament, config } = useTournamentDetails()
  const number = (value: number) => formatNumber(value, resolveLanguage(i18n.resolvedLanguage))
  return <Card className="border ring-0"><CardHeader><CardTitle>{t('tournaments.matchProgress')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-3"><Progress value={tournament.completedMatches / Math.max(1, config.maps.length) * 100} />{config.maps.map((id, index) => <div key={id} className="flex items-center justify-between gap-3 rounded-lg border p-3"><span>{number(index + 1)}. {mapCatalog.find(map => map.id === id)?.name ?? id}</span><span className="text-xs text-muted-foreground">{tournament.matchEvidenceAvailable === false && !tournament.mapProgressAvailable && tournament.status !== 'upcoming' ? '—' : t(tournament.matchEvidenceAvailable === false && !tournament.mapProgressAvailable ? 'tournaments.upcoming' : index < tournament.completedMatches ? 'tournaments.completed' : tournament.status === 'ongoing' && index === tournament.completedMatches ? 'tournaments.ongoing' : 'tournaments.upcoming')}</span></div>)}<p className="text-sm text-muted-foreground">{t('tournamentDetails.resultsPending')}</p></CardContent></Card>
}
