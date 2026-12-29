import { MatchStatistics } from '@/components/organisms/match-statistics'
import { useTournamentDetails } from './tournament-details-context'
export { MatchStatisticsSkeleton as TournamentStatisticsSkeleton } from '@/components/organisms/match-statistics'

export function TournamentStatisticsPage() {
  const { results, resultsPending, resultsError, detail } = useTournamentDetails()
  return <MatchStatistics results={results} resultsPending={resultsPending} resultsError={resultsError} phase={detail?.run?.phase} />
}
