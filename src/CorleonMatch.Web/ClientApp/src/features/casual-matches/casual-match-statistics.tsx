import type { CasualMatchDetail } from '@/api/generated/models'
import { useGetTournamentResults } from '@/api/generated/tournament-results/tournament-results'
import { MatchStatistics } from '@/components/organisms/match-statistics'
import { CasualMatchScoreSummary } from './casual-match-score-summary'
import { deathmatchKind } from './casual-match-labels'

export function CasualMatchStatistics({ match }: { match: CasualMatchDetail }) {
  const query = useGetTournamentResults(match.id, { query: { refetchInterval: 5000 } })
  const hasAnalysis = query.data?.maps.some(map => map.analysisStatus === 'Succeeded' || map.players.some(player => player.kills != null))
  const hasScores = match.players.some(player => player.kills != null || player.deaths != null)
  return <><MatchStatistics results={query.data} resultsPending={query.isPending} resultsError={query.isError}
    phase={match.phase} deathmatch={match.kind === deathmatchKind} />
    {!query.isPending && !hasAnalysis && hasScores && <CasualMatchScoreSummary match={match} />}
  </>
}
