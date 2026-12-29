import type { Match } from './replay'
import { frameAt, PF } from '@gdrjs/core'

function objectiveEndedAt(match: Match, time: number, since: number, position?: [number, number, number]) {
  return match.events.some(e => e.t >= since && e.t <= time &&
    (e.type === 'bomb' && (e.action === 'defused' || e.action === 'exploded') ||
      e.type === 'round_end' && (e.reason === 'bomb_defused' || e.reason === 'bomb_exploded'))) ||
    !!position && match.bursts.some(e => e.kind === 'explosion' && e.radius >= 1750 && e.t >= since && e.t <= time &&
      Math.hypot(e.pos[0] - position[0], e.pos[1] - position[1], e.pos[2] - position[2]) < 32)
}

// Reconstruct from replay time so pausing and seeking never depend on wall-clock timers.
export function plantedBombAt(match: Match, time: number) {
  const start = match.rounds.findLast(round => round.start <= time)?.start ?? 0
  const bomb = match.bombs.findLast(value => value.t >= start && value.t <= time)
  if (!bomb || bomb.active === false) return undefined
  const plant = match.events.findLast(e => e.t >= start && e.t <= time && e.type === 'bomb' && e.action === 'planted')
  if (bomb.active === undefined && !plant) return undefined
  const plantedAt = plant?.t ?? match.bombs.find(value => value.t >= start && value.t <= time)?.t ?? bomb.t
  if (objectiveEndedAt(match, time, plantedAt, bomb.pos)) return undefined
  return bomb
}

export type ReplayObjectiveState = {
  bombRemaining?: number
  defuse?: { progress?: number; remaining?: number }
}

export function replayObjectiveAt(match: Match, time: number, selected: number): ReplayObjectiveState | undefined {
  const start = match.rounds.findLast(round => round.start <= time)?.start ?? 0
  const plant = match.events.findLast(e => e.t >= start && e.t <= time && e.type === 'bomb' && e.action === 'planted')
  const timer = match.bombTimers?.findLast(value => value.t >= start && value.t <= time)
  const bomb = plantedBombAt(match, time)
  if ((!plant && !bomb && timer?.active !== true) || timer?.active === false) return undefined
  const position = match.bombs.findLast(value => value.t >= start && value.t <= time)?.pos
  if (objectiveEndedAt(match, time, plant?.t ?? start, position)) return undefined
  const timerLength = timer?.timerLength ?? bomb?.timerLength
  const bombRemaining = plant && timerLength !== undefined ? Math.max(0, plant.t + timerLength - time) : undefined
  const attempt = match.defuses?.findLast(action => action.player === selected && action.t >= start && action.t <= time)
  const frame = frameAt(match.frames, time)
  const flags = frame >= 0 ? match.tracks[selected]?.flags[frame] : undefined
  if (flags !== undefined && (flags & (PF.Present | PF.Alive)) !== (PF.Present | PF.Alive)) return { bombRemaining }
  if (!attempt?.active || match.events.some(e => e.type === 'kill' && e.victim === selected && e.t >= attempt.startedAt && e.t <= time))
    return { bombRemaining }
  const duration = attempt.duration
  if (duration === undefined || !Number.isFinite(duration) || duration <= 0) return { bombRemaining, defuse: {} }
  const endsAt = attempt.endsAt ?? attempt.startedAt + duration
  const remaining = endsAt - time
  return { bombRemaining, defuse: remaining > 0 ? {
    remaining, progress: Math.max(0, Math.min(1, 1 - remaining / duration)),
  } : undefined }
}
