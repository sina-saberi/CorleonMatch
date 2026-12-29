import { frameAt, lerpAngle, PF, type PlayerTrack, type Replay } from '@gdrjs/core'

export type Match = Pick<Replay, 'info' | 'players' | 'frames' | 'tracks' | 'rounds' | 'events' | 'warnings' | 'strings' | 'teamNames' | 'inventory' | 'grenades'> & {
  motion: Motion[]
  views: ViewSample[][]
  bombs: BombPosition[]
  defuses: DefuseAction[]
  bombTimers: BombTimerSample[]
  bursts: VisualBurst[]
  bloodHits: BloodHit[]
}

export interface BloodHit { t: number; pos: [number, number, number]; victim?: number }
export interface VisualBurst { t: number; pos: [number, number, number]; kind: 'explosion' | 'light'; radius: number }
export interface BombPosition { t: number; pos: [number, number, number]; angles?: [number, number, number]; active?: boolean; timerLength?: number }
export interface DefuseAction { t: number; player: number; startedAt: number; active: boolean; duration?: number; endsAt?: number }
export interface BombTimerSample { t: number; active?: boolean; timerLength?: number }
export interface ViewSample { t: number; fov: number }

export type ParseMessage =
  | { progress: number }
  | { error: string }
  | { match: Match }

export function mapName(path: string) {
  return path.replaceAll('\\', '/').split('/').pop()!.replace(/\.bsp$/i, '').toLowerCase()
}

export function visible(track: PlayerTrack, i: number) {
  return (track.flags[i] & (PF.Present | PF.Alive)) === (PF.Present | PF.Alive)
    && (track.team[i] === 2 || track.team[i] === 3)
    && (track.x[i] !== 0 || track.y[i] !== 0 || track.z[i] !== 0)
}

type Recorded = Replay['events'][number]
type Shot = Extract<Recorded, { type: 'shot' }>
export interface ShotView { origin: [number, number, number]; pitch: number; yaw: number }
export type KnifeAttackKind = 'slash' | 'stab'
export type RecordedShot = Shot & { view?: ShotView; knife?: KnifeAttackKind }
type Kill = Extract<Recorded, { type: 'kill' }>

interface EyeTrack {
  time: Float64Array
  x: Float32Array
  y: Float32Array
  z: Float32Array
  pitch: Float32Array
  yaw: Float32Array
}

interface Motion {
  phase: Float32Array
  airStart: Float32Array
  landedAt: Float32Array
  shots: (RecordedShot & { ordinal: number })[]
  deaths: Kill[]
  eye?: EyeTrack
}

function continuous(p: PlayerTrack, i: number, j: number, dt: number) {
  return dt > 0 && dt < 0.3 && visible(p, i) && visible(p, j) && p.team[i] === p.team[j]
    && Math.hypot(p.x[j] - p.x[i], p.y[j] - p.y[i], p.z[j] - p.z[i]) < 96
}

// Precompute stride phase once in the parser worker. Only horizontal, continuous
// ground travel advances the cycle. No elapsed wall time or inferred root motion.
export function indexMotion(frames: Replay['frames'], tracks: PlayerTrack[], events: Recorded[]): Motion[] {
  const motion: Motion[] = tracks.map(p => {
    const phase = new Float32Array(frames.count)
    const airStart = new Float32Array(frames.count).fill(-1)
    const landedAt = new Float32Array(frames.count).fill(-1)
    for (let i = 0; i < frames.count; i++) {
      if (!visible(p, i)) continue
      const dt = frames.time[i] - frames.time[i - 1]
      const connected = i > 0 && continuous(p, i - 1, i, dt)
      if (p.flags[i] & PF.Air) {
        airStart[i] = connected && airStart[i - 1] >= 0 ? airStart[i - 1] : frames.time[i]
      }
      if (!connected) continue
      if (airStart[i] < 0) {
        const start = airStart[i - 1] >= 0 ? frames.time[i] : landedAt[i - 1]
        if (start >= 0 && frames.time[i] - start < 0.36) landedAt[i] = start
      }
      phase[i] = phase[i - 1]
      if (p.flags[i] & PF.Air || p.flags[i - 1] & PF.Air) continue
      const length = Math.hypot(p.x[i] - p.x[i - 1], p.y[i] - p.y[i - 1])
      const stride = p.flags[i] & PF.Ducking ? 61 : length / dt > 145 ? 154 : 110
      if (length / dt > 8) phase[i] += length / stride
    }
    return { phase, airStart, landedAt, shots: [] as (RecordedShot & { ordinal: number })[], deaths: [] as Kill[] }
  })
  for (const e of events) {
    if (e.type === 'shot' && e.player !== undefined) motion[e.player]?.shots.push({ ...e, ordinal: 0 })
    if (e.type === 'kill') motion[e.victim]?.deaths.push(e)
  }
  for (const [id, m] of motion.entries()) {
    m.shots.sort((a, b) => a.t - b.t || a.tick - b.tick)
    // Some demos contain both game-event and temporary-entity firing records.
    // Collapse only visual triggers; preserve the original event stream.
    m.shots = m.shots.filter((shot, i, shots) => i === 0 || shot.weapon !== shots[i - 1].weapon || Math.abs(shot.t - shots[i - 1].t) >= 0.001)
    m.deaths.sort((a, b) => a.t - b.t || a.tick - b.tick)
    let elites = 0, knives = 0
    for (const shot of m.shots) {
      if (shot.weapon.replace(/^weapon_/, '') === 'elite') shot.ordinal = elites++
      if (shot.knife === 'slash') shot.ordinal = knives++
    }
    m.eye = indexEyes(frames, tracks[id], m.shots)
  }
  return motion
}

// Merge exact firing views into the sampled eye timeline once in the worker.
// Replace nearly coincident float32 frame timestamps rather than creating a
// sub-millisecond aim snap. No target positions or kill outcomes are used.
function indexEyes(frames: Replay['frames'], track: PlayerTrack, shots: RecordedShot[]): EyeTrack | undefined {
  const views = shots.flatMap(shot => shot.view ? [{ t: shot.t, ...shot.view }] : [])
  if (!views.length) return undefined
  const count = frames.count + views.length
  const eye: EyeTrack = { time: new Float64Array(count), x: new Float32Array(count), y: new Float32Array(count),
    z: new Float32Array(count), pitch: new Float32Array(count), yaw: new Float32Array(count) }
  let frame = 0, shot = 0, used = 0
  while (frame < frames.count || shot < views.length) {
    const view = views[shot]
    const coincident = frame < frames.count && view && Math.abs(frames.time[frame] - view.t) < 0.001
    if (view && (frame >= frames.count || coincident || view.t < frames.time[frame])) {
      eye.time[used] = view.t
      eye.x[used] = view.origin[0]; eye.y[used] = view.origin[1]; eye.z[used] = view.origin[2]
      eye.pitch[used] = view.pitch; eye.yaw[used] = view.yaw
      shot++
      if (coincident) frame++
    } else {
      eye.time[used] = frames.time[frame]
      eye.x[used] = track.x[frame]; eye.y[used] = track.y[frame]
      eye.z[used] = track.z[frame] + (track.flags[frame] & PF.Ducking ? 47 : 64)
      eye.pitch[used] = track.pitch[frame]; eye.yaw[used] = track.yaw[frame]
      frame++
    }
    used++
  }
  return { time: eye.time.subarray(0, used), x: eye.x.subarray(0, used), y: eye.y.subarray(0, used),
    z: eye.z.subarray(0, used), pitch: eye.pitch.subarray(0, used), yaw: eye.yaw.subarray(0, used) }
}

function eyeAt(eye: EyeTrack, time: number): ShotView {
  let low = 0, high = eye.time.length
  while (low < high) {
    const mid = (low + high) >>> 1
    if (eye.time[mid] <= time) low = mid + 1
    else high = mid
  }
  const i = Math.max(0, low - 1), j = Math.min(i + 1, eye.time.length - 1)
  const span = eye.time[j] - eye.time[i]
  const fraction = span > 0 ? Math.max(0, Math.min(1, (time - eye.time[i]) / span)) : 0
  const mix = (values: Float32Array) => values[i] + (values[j] - values[i]) * fraction
  return { origin: [mix(eye.x), mix(eye.y), mix(eye.z)], pitch: lerpAngle(eye.pitch[i], eye.pitch[j], fraction),
    yaw: lerpAngle(eye.yaw[i], eye.yaw[j], fraction) }
}

function latest<E extends { t: number }>(list: E[], time: number): E | undefined {
  let lo = 0, hi = list.length
  while (lo < hi) {
    const mid = (lo + hi) >>> 1
    if (list[mid].t <= time) lo = mid + 1
    else hi = mid
  }
  return list[lo - 1]
}

function travel(p: PlayerTrack, i: number, j: number, dt: number) {
  if (!continuous(p, i, j, dt)) return 'idle'
  const dx = p.x[j] - p.x[i], dy = p.y[j] - p.y[i]
  const speed = Math.hypot(dx, dy) / dt
  if (speed < 10) return 'idle'
  const heading = Math.atan2(dy, dx) - p.yaw[i] * Math.PI / 180
  const forward = Math.cos(heading), left = Math.sin(heading)
  const suffix = Math.abs(left) > Math.abs(forward)
    ? (left > 0 ? '_left' : '_right') : (forward < 0 ? '_back' : '')
  return (speed > 145 ? 'run' : 'walk') + suffix
}

function deathSample(match: Match, p: PlayerTrack, death: Kill, time: number, i: number) {
  if (time - death.t > 3.4) return -1
  const start = frameAt(match.frames, death.t)
  if (start < 0 || match.rounds.some(r => r.start > death.t && r.start <= time)) return -1
  // A return to a live sample after an absence takes precedence over the death clip.
  for (let f = start + 1; f <= i; f++) {
    if (visible(p, f) && !visible(p, f - 1)) return -1
  }
  for (let f = start; f >= 0 && death.t - match.frames.time[f] <= 0.32; f--) {
    if (visible(p, f)) return f
  }
  return -1
}

export function sample(match: Match, time: number) {
  const { frames, tracks, motion, strings } = match
  const frame = frameAt(frames, time)
  const poses = new Map<number, Pose>()
  if (frame < 0) return poses

  for (const [id, p] of tracks.entries()) {
    const history = motion[id]
    const death = latest(history.deaths, time)
    const anchor = death ? deathSample(match, p, death, time, frame) : -1
    const dying = anchor >= 0
    const i = dying ? anchor : frame
    if (!visible(p, i)) continue
    const j = Math.min(i + 1, frames.count - 1)
    const dt = frames.time[j] - frames.time[i]
    const blend = !dying && continuous(p, i, j, dt)
    const fraction = blend ? (time - frames.time[i]) / dt : 0
    const mix = (v: Float32Array) => v[i] + (v[j] - v[i]) * fraction
    const move = travel(p, i, j, dt)
    const air = history.airStart[i]
    const landed = history.landedAt[i]
    const crouched = !!(p.flags[i] & PF.Ducking)
    const prev = travel(p, i - 1, i, frames.time[i] - frames.time[i - 1])
    const shot = latest(history.shots, time)
    const age = shot ? time - shot.t : Infinity
    const item = strings[p.weapon[i]] ?? ''
    const fire = shot && age < (shot.knife ? 1.5 : 0.34) && !dying && (!death || shot.t > death.t)
      && !match.rounds.some(r => r.start > shot.t && r.start <= time)
    const throwing = !dying ? match.grenades.find(g => g.thrower === id && time >= g.t0 - 0.18 && time < g.t0 + 0.35) : undefined
    poses.set(id, {
      x: mix(p.x), y: mix(p.y), z: mix(p.z),
      yaw: lerpAngle(p.yaw[i], p.yaw[j], fraction), pitch: mix(p.pitch),
      team: p.team[i], hp: p.hp[i], armor: p.armor[i],
      crouched, state: move, lastState: prev,
      priorCrouch: i > 0 && !!(p.flags[i - 1] & PF.Ducking),
      phase: mix(history.phase), sinceSample: time - frames.time[i],
      airborne: air >= 0 ? time - air : undefined,
      landing: landed >= 0 ? time - landed : undefined,
      death: death && dying ? time - death.t : undefined,
      item: dying ? '' : item,
      shot: fire ? { age, item: shot.weapon, ordinal: shot.ordinal, knife: shot.knife } : undefined,
      fov: !dying ? latest(match.views[id] ?? [], time)?.fov : undefined,
      eye: !dying && blend && history.eye ? eyeAt(history.eye, time) : undefined,
      throwing, throwAge: throwing ? time - throwing.t0 : undefined,
    })
  }
  return poses
}

export interface Pose {
  x: number
  y: number
  z: number
  yaw: number
  pitch: number
  team: number
  hp: number
  armor: number
  crouched: boolean
  priorCrouch: boolean
  state: string
  lastState: string
  phase: number
  sinceSample: number
  airborne?: number
  landing?: number
  death?: number
  item: string
  shot?: { age: number, item: string, ordinal: number, knife?: KnifeAttackKind }
  fov?: number
  eye?: ShotView
  throwAge?: number
  throwing?: Match['grenades'][number]
}
