import { reportRatio, sumKnown, type ReportEntry, type ReportMatch } from '@/features/reports/report-data'

type CoveredEntry = ReportEntry & { purchaseSpending: number; rounds: number }

function summarize(entries: CoveredEntry[]) {
  const spending = sumKnown(entries.map(entry => entry.purchaseSpending))
  const rounds = entries.reduce((sum, entry) => sum + entry.rounds, 0)
  const kills = sumKnown(entries.map(entry => entry.kills))
  return {
    spending,
    rounds,
    kills,
    averagePurchase: reportRatio(spending, rounds),
    costPerKill: reportRatio(spending, kills),
  }
}

export function economyReport(matches: ReportMatch[]) {
  const covered = matches.map(match => ({
    match,
    entries: match.players.filter((entry): entry is CoveredEntry =>
      entry.purchaseSpending != null && entry.rounds != null && entry.rounds > 0),
  })).filter(({ entries }) => entries.length > 0)

  const entries = covered.flatMap(item => item.entries)
  const byPlayer = new Map<string, CoveredEntry[]>()
  for (const entry of entries) {
    const history = byPlayer.get(entry.player.id)
    if (history) history.push(entry)
    else byPlayer.set(entry.player.id, [entry])
  }

  return {
    total: summarize(entries),
    coveredPlayers: entries.length,
    totalPlayers: matches.reduce((sum, match) => sum + match.players.length, 0),
    matches: covered.map(({ match, entries }) => ({
      id: match.id, map: match.map, tournamentName: match.tournamentName, ...summarize(entries),
    })),
    players: [...byPlayer.values()].map(history => ({
      player: history[0].player, ...summarize(history),
    })),
  }
}
