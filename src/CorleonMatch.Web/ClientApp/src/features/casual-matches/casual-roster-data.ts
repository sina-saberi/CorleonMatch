import type { TeamAssignments } from '@/lib/team-balance'

export function reconcileCasualRoster(teams: TeamAssignments, bots: readonly string[], selected: readonly string[], replaceBots: boolean): TeamAssignments {
  const retain = (id: string) => !replaceBots || !bots.includes(id) || selected.includes(id)
  const next: TeamAssignments = [teams[0].filter(retain), teams[1].filter(retain)]
  const existing = new Set(next.flat())
  for (const id of selected) {
    if (existing.has(id)) continue
    next[next[0].length <= next[1].length ? 0 : 1].push(id)
    existing.add(id)
  }
  // Saved casual rosters require players on both teams, including after bot removal.
  if (!next[0].length && next[1].length > 1) next[0].push(next[1].splice(-1)[0])
  if (!next[1].length && next[0].length > 1) next[1].push(next[0].splice(-1)[0])
  return next
}
