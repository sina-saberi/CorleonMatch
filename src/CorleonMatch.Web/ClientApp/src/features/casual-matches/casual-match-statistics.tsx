import type { CasualMatchDetail, TournamentResults } from '@/api/generated/models'
import { MatchStatistics } from '@/components/organisms/match-statistics'
import { CasualMatchScoreSummary } from './casual-match-score-summary'
import { deathmatchKind } from './casual-match-labels'

export function CasualMatchStatistics({ match, results, resultsPending, resultsError }: {
  match: CasualMatchDetail; results?: TournamentResults; resultsPending: boolean; resultsError: boolean
}) {
  const hasAnalysis = results?.maps.some(map => map.analysisStatus === 'Succeeded' || map.players.some(player => player.kills != null))
  const hasScores = match.players.some(player => player.kills != null || player.deaths != null)
  return <><MatchStatistics results={results} resultsPending={resultsPending} resultsError={resultsError}
    phase={match.phase} deathmatch={match.kind === deathmatchKind} />
    {!resultsPending && !hasAnalysis && hasScores && <CasualMatchScoreSummary match={match} />}
  </>
}
