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

  const purchaseRounds = entries.flatMap(entry => entry.roundPurchases ?? [])
  const categories = (['primary', 'secondary', 'armor', 'grenades', 'equipment', 'other'] as const).map(category => ({
    category, spending: purchaseRounds.reduce((sum, round) => sum + Number(round.categories?.find(c => c.category === category)?.spending ?? 0), 0),
  }))
  const categorizedRounds = purchaseRounds.filter(round => round.categories != null).length
  const uncategorizedSpending = purchaseRounds.filter(round => round.categories == null).reduce((sum, round) => sum + Number(round.spending), 0)
  const buyTypes = (['eco', 'force', 'full'] as const).map((type, index) => {
    const rounds = purchaseRounds.filter(round => Number(round.spending) < 1500 ? index === 0 : Number(round.spending) < 4000 ? index === 1 : index === 2)
    return { type, rounds: rounds.length, wins: rounds.filter(round => round.won).length, winRate: reportRatio(rounds.filter(round => round.won).length, rounds.length) }
  })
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
    purchaseRounds: purchaseRounds.length, categorizedRounds, uncategorizedSpending, categories, buyTypes,
  }
}
