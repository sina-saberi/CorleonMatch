import { frameAt, PF } from '@gdrjs/core'
import type { Match } from './engine/replay'
import type { ReplayRosterPlayer } from '@/api/generated/models'

export type ReplaySide = 'T' | 'CT' | 'unknown'
export type ReplayPlayerRow = {
  id: number
  name: string
  side: ReplaySide
  team: 'Alpha' | 'Bravo' | 'unknown'
  kills: number
  deaths: number
  assists: number | null
  damage: number | null
  health: number | null
  armor: number | null
  inventory: string[] | null
  activeWeapon: string | null
}
export type ReplayEventRow = {
  id: string
  time: number
  tick: number
  round: number | undefined
  title: string
  detail: string
  searchText?: string
  equipment?: string
  weapon?: string
  headshot?: boolean
  playerId?: number
}

export const sideName = (side: number | undefined): ReplaySide => side === 2 ? 'T' : side === 3 ? 'CT' : 'unknown'

export function playerSide(match: Match, id: number | undefined, time: number): ReplaySide {
  if (id === undefined) return 'unknown'
  const frame = frameAt(match.frames, time)
  // Never apply the final team backwards to an earlier, absent sample.
  return sideName(frame >= 0 ? match.tracks[id]?.team[frame] : undefined)
}

type Totals = { time: number, kills: number, deaths: number, assists: number, damage: number }
export function indexStatistics(match: Match, roster: ReplayRosterPlayer[]) {
  const history = match.players.map(() => [{ time: -Infinity, kills: 0, deaths: 0, assists: 0, damage: 0 }])
  const hasDamage = match.events.some(event => event.type === 'hurt')
  // CS:S generally has no recorded assister. Absence is not a measured zero.
  const hasAssists = match.events.some(event => event.type === 'kill' && event.assister !== undefined)
  function add(id: number | undefined, time: number, key: 'kills' | 'deaths' | 'assists' | 'damage', amount = 1) {
    if (id === undefined || !history[id]) return
    const previous = history[id][history[id].length - 1]
    history[id].push({ ...previous, time, [key]: previous[key] + amount })
  }
  for (const event of match.events) {
    if (event.type === 'kill') {
      add(event.victim, event.t, 'deaths')
      if (event.killer !== event.victim) add(event.killer, event.t, 'kills')
      add(event.assister, event.t, 'assists')
    }
    if (event.type === 'hurt' && event.attacker !== undefined && event.attacker !== event.victim) {
      const attacker = playerSide(match, event.attacker, event.t)
      const victim = playerSide(match, event.victim, event.t)
      if (attacker !== 'unknown' && victim !== 'unknown' && attacker !== victim) {
        add(event.attacker, event.t, 'damage', Math.max(0, event.damage))
      }
    }
  }
  return (time: number): ReplayPlayerRow[] => {
    const frame = frameAt(match.frames, time)
    return match.players.map(player => {
      const entries: Totals[] = history[player.id]
      let low = 0, high = entries.length
      while (low < high) {
        const mid = (low + high) >>> 1
        if (entries[mid].time <= time) low = mid + 1
        else high = mid
      }
      const totals = entries[Math.max(0, low - 1)]
      const track = match.tracks[player.id]
      const present = frame >= 0 && !!track && !!(track.flags[frame] & PF.Present) &&
        (track.team[frame] === 2 || track.team[frame] === 3)
      const alive = present && !!(track.flags[frame] & PF.Alive)
      return {
        id: player.id, name: player.name, side: playerSide(match, player.id, time),
        team: replayTeam(player, roster),
        kills: totals.kills, deaths: totals.deaths,
        assists: hasAssists ? totals.assists : null, damage: hasDamage ? totals.damage : null,
        // Read the current sample, not the retained living pose used for death animation.
        health: present ? alive ? track.hp[frame] : 0 : null,
        armor: alive ? track.armor[frame] : null,
        inventory: alive ? replayInventoryAt(match.inventory?.[player.id], time) : null,
        activeWeapon: alive ? match.strings[track.weapon[frame]] || null : null,
      }
    })
  }
}

export function replayInventoryAt(history: Match['inventory'][number] | undefined, time: number): string[] | null {
  if (!history?.length) return null
  let low = 0, high = history.length
  while (low < high) {
    const mid = (low + high) >>> 1
    if (history[mid].t <= time) low = mid + 1
    else high = mid
  }
  // Before the first snapshot, the carried items are unknown rather than empty.
  return low ? history[low - 1].items : null
}

export function initialView(match: Match) {
  for (let frame = 0; frame < match.frames.count; frame++) {
    const id = match.tracks.findIndex(track => (track.flags[frame] & 3) === 3 &&
      (track.team[frame] === 2 || track.team[frame] === 3) &&
      (track.x[frame] !== 0 || track.y[frame] !== 0 || track.z[frame] !== 0))
    if (id >= 0) return { id, time: match.frames.time[frame] }
  }
  return { id: -1, time: 0 }
}

export function replayTeam(player: Match['players'][number] | undefined, roster: ReplayRosterPlayer[]): ReplayPlayerRow['team'] {
  if (!player) return 'unknown'
  const candidates = roster.filter(entry => player.bot ? entry.isBot && entry.name === player.name
    : !!player.steamId && !entry.isBot && entry.steamId64 === player.steamId)
  const teams = new Set(candidates.map(entry => entry.team))
  if (teams.size !== 1) return 'unknown'
  const team = [...teams][0]
  return team === 'Alpha' || team === 'Bravo' ? team : 'unknown'
}

export function roundWinnerTeam(match: Match, roster: ReplayRosterPlayer[], time: number, winner: number): ReplayPlayerRow['team'] {
  if (winner !== 2 && winner !== 3) return 'unknown'
  const teams = new Set(match.players.filter(player => playerSide(match, player.id, time) === sideName(winner))
    .map(player => replayTeam(player, roster)).filter(team => team !== 'unknown'))
  return teams.size === 1 ? [...teams][0] : 'unknown'
}

export function indexRoundScores(match: Match, roster: ReplayRosterPlayer[]) {
  // Source scoreboard counters can reset or retain side totals at halftime.
  // Attribute each recorded outcome to the frozen team at the event's own time.
  let alpha = 0, bravo = 0, known = true
  const scores = [{ time: match.rounds[0]?.start ?? Infinity, alpha, bravo, known }]
  for (const event of match.events) {
    if (event.type !== 'round_end') continue
    const team = roundWinnerTeam(match, roster, event.t, event.winner)
    if (team === 'Alpha') alpha++
    else if (team === 'Bravo') bravo++
    else if (event.winner === 2 || event.winner === 3) known = false
    scores.push({ time: event.t, alpha, bravo, known })
  }
  return (time: number) => {
    const score = scores.findLast(score => score.time <= time)
    return score?.known ? { alpha: score.alpha, bravo: score.bravo } : undefined
  }
}
