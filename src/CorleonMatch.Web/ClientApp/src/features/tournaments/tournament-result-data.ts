import type { TournamentMapResult, TournamentPlayerResult, AgentRosterMember } from '@/api/generated/models'

type NumericMetric = 'rounds' | 'kills' | 'deaths' | 'assists' | 'headshots' | 'effectiveEnemyDamage' | 'shots' | 'hits'
export const metricNumber = (value: number | string | null | undefined): number | null => {
  if (value == null) return null
  const parsed = Number(value)
  return Number.isFinite(parsed) ? parsed : null
}
export const completeSum = (values: (number | null)[]): number | null =>
  values.length === 0 || values.some(value => value == null) ? null : values.reduce<number>((total, value) => total + value!, 0)
const ratio = (a: number | null, b: number | null) => a == null || b == null || b === 0 ? null : a / b

export function tournamentWinner(maps: TournamentMapResult[]): 'Alpha' | 'Bravo' | 'Draw' | null {
  if (!maps.length || !maps.every(map => map.completed && map.alphaScore != null && map.bravoScore != null)) return null
  const alpha = maps.filter(map => Number(map.alphaScore) > Number(map.bravoScore)).length
  const bravo = maps.filter(map => Number(map.bravoScore) > Number(map.alphaScore)).length
  return alpha === bravo ? 'Draw' : alpha > bravo ? 'Alpha' : 'Bravo'
}

export function playerMapMetrics(player?: TournamentPlayerResult) {
  const kills = metricNumber(player?.kills), deaths = metricNumber(player?.deaths)
  return { kills, kd: ratio(kills, deaths), adr: ratio(metricNumber(player?.effectiveEnemyDamage), metricNumber(player?.rounds)) }
}

export function tournamentPlayerRows(maps: TournamentMapResult[], roster: AgentRosterMember[]) {
  const completed = maps.filter(map => map.completed)
  return roster.map(player => {
    const stats = completed.map(map => map.players.find(row => row.userId === player.userId))
    const sum = (key: NumericMetric) => completeSum(stats.map(row => metricNumber(row?.[key])))
    const kills = sum('kills'), deaths = sum('deaths'), headshots = sum('headshots')
    return { id: player.userId, name: player.displayName, team: player.team, isBot: player.isBot,
      kills, deaths, kd: ratio(kills, deaths), hs: ratio(headshots, kills),
      adr: ratio(sum('effectiveEnemyDamage'), sum('rounds')), accuracy: ratio(sum('hits'), sum('shots')),
      // TODO(BACKEND_REPORT): no agreed rating algorithm or persisted rating evidence exists.
      rating: null as number | null,
      coverage: stats.filter((row): row is TournamentPlayerResult => row != null).map(row => row.coverageJson).join('\n'),
    }
  })
}

export function tournamentTeamComparisons(maps: TournamentMapResult[]) {
  const completed = maps.filter(map => map.completed)
  const score = (team: 'Alpha' | 'Bravo') => completeSum(completed.map(map => metricNumber(team === 'Alpha' ? map.alphaScore : map.bravoScore)))
  const kills = (team: string) => completeSum(completed.map(map => {
    const roster = map.players.filter(player => player.team === team)
    return completeSum(roster.map(player => metricNumber(player.kills)))
  }))
  const eligibleRounds = completed.map(map => map.rounds.filter(round => round.eligible))
  const sideCoverage = completed.length > 0 && completed.every((map, index) => {
    const rounds = eligibleRounds[index]
    const alpha = metricNumber(map.alphaScore), bravo = metricNumber(map.bravoScore)
    return alpha != null && bravo != null && rounds.length === alpha + bravo &&
      rounds.every(round => (round.counterTerroristTeam === 'Alpha' || round.counterTerroristTeam === 'Bravo') &&
        (round.winner === 'Alpha' || round.winner === 'Bravo')) &&
      rounds.filter(round => round.winner === 'Alpha').length === alpha &&
      rounds.filter(round => round.winner === 'Bravo').length === bravo
  })
  const sideWins = (team: string, ct: boolean) => !sideCoverage ? null : eligibleRounds.flat()
    .filter(round => round.winner === team && (round.counterTerroristTeam === team) === ct).length
  const halfOpeners = eligibleRounds.map(rounds => rounds.filter((round, index) =>
    index === 0 || round.counterTerroristTeam !== rounds[index - 1].counterTerroristTeam))
  const openerWins = (team: string) => !sideCoverage || halfOpeners.some(rounds => rounds.length < 1 || rounds.length > 2)
    ? null : halfOpeners.flat().filter(round => round.winner === team).length
  return [
    { label: 'rounds', a: score('Alpha'), b: score('Bravo') },
    { label: 'kills', a: kills('Alpha'), b: kills('Bravo') },
    { label: 'tSide', a: sideWins('Alpha', false), b: sideWins('Bravo', false) },
    { label: 'ctSide', a: sideWins('Alpha', true), b: sideWins('Bravo', true) },
    // TODO(BACKEND_REPORT): round economy, clutches, utility damage and plant events are not persisted.
    { label: 'pistolRounds', a: openerWins('Alpha'), b: openerWins('Bravo') },
    ...(['clutches', 'utilityDamage', 'plants'] as const).map(label => ({ label, a: null, b: null })),
  ] as const
}

export function tournamentWeapons(maps: TournamentMapResult[]) {
  const completed = maps.filter(m => m.completed)
  const players = completed.flatMap(m => m.players)
  const known = players.length > 0 && completed.every(m => m.players.length > 0) && players.every(p => p.combatBreakdown != null)
  const all = players.flatMap(p => p.combatBreakdown?.weapons ?? [])
  const total = all.reduce((sum,w) => sum + Number(w.kills), 0)
  return ['ak47','m4a1','awp','deagle','usp'].map(id => {
    const rows = all.filter(w => w.weapon === id)
    const kills = known ? rows.reduce((s,w) => s + Number(w.kills), 0) : null
    return { id, kills, hs: known ? rows.reduce((s,w) => s + Number(w.headshots), 0) : null,
      share: kills == null || total === 0 ? null : kills / total }
  })
}
