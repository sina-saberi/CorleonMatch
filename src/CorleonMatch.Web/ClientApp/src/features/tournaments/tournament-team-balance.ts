import { previewPlayers } from '@/features/players/player-preview-data'

export type TeamAssignments = [string[], string[]]
export const playerRating = (name: string) => previewPlayers.find(player => player.name === name)?.rating ?? 0
export const teamRating = (team: string[]) => team.reduce((total, name) => total + playerRating(name), 0)

export function initialTeams(players: string[]): TeamAssignments {
  return [players.filter((_, i) => i % 2 === 0), players.filter((_, i) => i % 2 === 1)]
}

// Exhaustive balance of the small preview roster, preserving equal team sizes.
export function balanceTeams(players: string[]): TeamAssignments {
  let best = initialTeams(players)
  let difference = Math.abs(teamRating(best[0]) - teamRating(best[1]))
  const size = Math.ceil(players.length / 2)
  const total = teamRating(players)
  function search(index: number, selected: string[], rating: number) {
    if (selected.length === size) {
      const delta = Math.abs(total - 2 * rating)
      if (delta < difference) {
        difference = delta
        best = [[...selected], players.filter(name => !selected.includes(name))]
      }
      return
    }
    if (players.length - index < size - selected.length || index >= players.length) return
    search(index + 1, [...selected, players[index]], rating + playerRating(players[index]))
    search(index + 1, selected, rating)
  }
  search(0, [], 0)
  return best
}

export function swapPlayers(teams: TeamAssignments, first: string, second: string): TeamAssignments {
  if (first === second || !teams.flat().includes(first) || !teams.flat().includes(second)) return teams
  return teams.map(team => team.map(name => name === first ? second : name === second ? first : name)) as TeamAssignments
}
