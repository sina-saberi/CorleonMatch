import type { OpeningDuelEvent, TournamentPlayerResult } from '@/api/generated/models'

// Temporary visual-review fixture; remove when real replay data is connected.
export const previewPlayers: TournamentPlayerResult[] = [
  'Corleon', 'Ghost', 'Viper', 'Shadow', 'Raven',
  'Phoenix', 'Hunter', 'Zero', 'Reaper', 'Ace',
].map((name, index) => ({
  userId: 'preview-' + index,
  matchPlayerId: 'preview-match-' + index,
  name,
  isBot: false,
  team: index < 5 ? 'Alpha' : 'Bravo',
  rounds: 13,
  kills: [18, 12, 9, 7, 5, 16, 11, 8, 6, 4][index],
  deaths: [7, 8, 9, 10, 11, 6, 9, 10, 12, 13][index],
  assists: index % 5 + 2,
  headshots: index % 6 + 2,
  effectiveEnemyDamage: 1400 - index * 91,
  shots: 120,
  hits: 35,
  coverageJson: '{}',
  combatBreakdown: null,
}))

// Fictional in-game events for reviewing the event log layout.
export const previewEvents: OpeningDuelEvent[] = [0, 6, 2, 8, 1, 5].map((index, i) => {
  const killer = previewPlayers[index]
  const victim = previewPlayers[(index + 5) % 10]
  return {
    tournamentMapId: 'preview-map',
    map: 'de_dust2',
    roundSequence: i + 8,
    roundNumber: i + 8,
    tick: 12000 + i * 6400,
    weapon: ['ak47', 'm4a1', 'awp', 'usp', 'deagle', 'm4a1'][i],
    killer: { userId: killer.userId, name: killer.name, team: killer.team, side: killer.team === 'Alpha' ? 'T' : 'CT' },
    victim: { userId: victim.userId, name: victim.name, team: victim.team, side: victim.team === 'Alpha' ? 'T' : 'CT' },
    roundWinner: null,
    killerWonRound: null,
    killerPosition: null,
    victimPosition: null,
    positionStatus: 'unavailable',
    captureSequence: null,
    captureTick: null,
  }
})
// Persistent sample notifications for visual review only.
export const previewFeed: import('./spectator-event-feed').SpectatorFeedEvent[] = [
  { id: 'kill-1', team: 'Alpha', kind: 'kill', player: 'Corleon', detail: 'AK-47', target: 'Hunter', targetTeam: 'Bravo' },
  { id: 'kill-2', team: 'Bravo', kind: 'kill', player: 'Phoenix', detail: 'M4A1', target: 'Ghost', targetTeam: 'Alpha' },
  { id: 'plant', team: 'Alpha', kind: 'plant', player: 'Viper', detail: 'Bomb planted' },
  { id: 'defuse', team: 'Bravo', kind: 'defuse', player: 'Ace', detail: 'Bomb defused' },
  { id: 'round', team: 'Bravo', kind: 'round', player: 'Bravo', detail: 'Round won' },
]
