import type { BloodHit, BombPosition, BombTimerSample, DefuseAction, RecordedShot, ShotView, ViewSample, VisualBurst } from './replay'
import { PF, type BitReader } from '@gdrjs/core'
import { cssGame } from '@gdrjs/css'
import { createSource1Engine, slotPlayer, userPlayer, type Entity, type Source1Parser } from '@gdrjs/source1'

// CS:S sends firing effects as CTEFireBullets, not weapon_fire game events.
// GDR still owns demo framing, class tables, property decoding and player IDs.
const game = {
  ...cssGame,
  watch(cls: Entity['cls']) {
    if (['CTEFireBullets', 'CTEExplosion', 'CTEDynamicLight', 'CTEEffectDispatch', 'CTEPlayerAnimEvent'].includes(cls.name)) return Object.fromEntries(cls.props.map(p => [p.name, p.name]))
    return cssGame.watch(cls)
  },
  tempEntities(p: Source1Parser, data: BitReader, count: number, bursts: VisualBurst[] = [],
    onEffect?: (p: Source1Parser, entity: Entity, t: number) => void) {
    let previous: Entity | undefined
    try {
      for (let i = 0; i < (count || 1); i++) {
        const delay = data.readBit() ? data.readBits(8) / 100 : 0
        const cls = data.readBit() ? p.classes[data.readBits(p.classBits) - 1] : previous?.cls
        if (!cls) throw new Error('Temporary entity has no server class.')
        const entity: Entity = {
          index: -1, serial: 0, cls, dormant: false, watch: p.watchOf(cls),
          v: previous?.cls === cls ? { ...previous.v } : cls.name === 'CTEFireBullets' ? { m_iPlayer: 0 } : {},
        }
        p.applyUpdate(entity, data)
        previous = entity
        if (cls.name === 'CTEPlayerAnimEvent') {
          const index = Number(entity.v.m_hPlayer ?? 4095) & 2047
          const owner = p.entities[index]
          const active = p.entities[Number(owner?.v.weapon ?? 4095) & 2047]
          const event = Number(entity.v.m_iEvent ?? 0)
          const player = owner?.cls.name === 'CCSPlayer' ? slotPlayer(p, index - 1) : undefined
          // Source animation events 0/1 are primary/secondary attacks. Read
          // them only for the equipped knife; jumps/reloads are not attacks.
          const equippedKnife = player !== undefined && (p.b.state(player).weapon === 'knife' || active?.cls.name === 'CKnife')
          if (player !== undefined && equippedKnife && (event === 0 || event === 1)) {
            const t = p.b.t + delay
            const shot: RecordedShot = { type: 'shot', player, weapon: 'knife', t, tick: p.b.tick,
              pos: p.b.pos(player), knife: event === 0 ? 'slash' : 'stab' }
            const prior = p.b.events.find((e): e is RecordedShot => e.type === 'shot' && e.player === player && e.weapon === 'knife' && Math.abs(e.t - t) < 0.001)
            if (prior) prior.knife = shot.knife
            else p.b.event(shot)
          }
        }
        if (cls.name === 'CTEEffectDispatch') onEffect?.(p, entity, p.b.t + delay)
        if (cls.name === 'CTEExplosion' || cls.name === 'CTEDynamicLight') {
          const v = entity.v
          const xyz = v.m_vecOrigin
          const component = (axis: number) => Number(v['m_vecOrigin[' + axis + ']'] ?? 0)
          const pos: [number, number, number] = Array.isArray(xyz) ? [Number(xyz[0]), Number(xyz[1]), Number(xyz[2])]
            : [component(0), component(1), component(2)]
          const radius = Number(v.m_nRadius ?? v.m_fRadius ?? 100)
          const whiteLight = Number(v.r) === 255 && Number(v.g) === 255 && Number(v.b) === 255
          if (pos.every(Number.isFinite) && Number.isFinite(radius) && (cls.name === 'CTEExplosion' || whiteLight)) {
            bursts.push({ t: p.b.t + delay, pos, radius, kind: cls.name === 'CTEExplosion' ? 'explosion' : 'light' })
          }
        }
        if (cls.name !== 'CTEFireBullets') continue
        const slot = Number(entity.v.m_iPlayer)
        const player = Number.isInteger(slot) ? slotPlayer(p, slot) : undefined
        if (player === undefined) continue
        const weapon = p.b.state(player).weapon
        if (!weapon) continue
        const t = p.b.t + delay
        const origin = entity.v.m_vecOrigin
        const pitch = Number(entity.v['m_vecAngles[0]'] ?? 0), yaw = Number(entity.v['m_vecAngles[1]'] ?? 0)
        const angle = (value: number) => ((value + 180) % 360 + 360) % 360 - 180
        const view: ShotView | undefined = Array.isArray(origin) && origin.length >= 3
          && origin.every(Number.isFinite) && Number.isFinite(pitch) && Number.isFinite(yaw)
          ? { origin: [Number(origin[0]), Number(origin[1]), Number(origin[2])], pitch: angle(pitch), yaw: angle(yaw) } : undefined
        // A demo can carry both event forms; retain just one visual trigger.
        const prior = p.b.events.find((e): e is RecordedShot => e.type === 'shot' && e.player === player && Math.abs(e.t - t) < 0.001)
        if (prior) { if (view) prior.view = view; continue }
        const shot: RecordedShot = { type: 'shot', player, weapon, t, tick: p.b.tick, pos: p.b.pos(player), view }
        p.b.event(shot)
      }
    } catch (error) {
      // The payload is a bounded subreader, so other messages remain readable.
      p.b.warn('Temporary visual effects could not be decoded: ' + String(error))
    }
  },
}

// A fresh metadata sink per parse avoids shared state between recordings.
export function createCssReplayEngine(views: ViewSample[][] = [], bombs: BombPosition[] = [], bursts: VisualBurst[] = [], bloodHits: BloodHit[] = [], defuses: DefuseAction[] = [], bombTimers: BombTimerSample[] = []) {
  const effectNames = new Map<number, string>()
  let plantedAt: number | undefined
  let serverTimeOffset: number | undefined
  let bombResolved = false
  const nativeDefusing = new Set<number>()
  const activeDefuses = new Map<number, DefuseAction>()
  const recordDefuse = (action: DefuseAction) => { activeDefuses.set(action.player, action); defuses.push(action) }
  const endDefuse = (player: number, time: number) => {
    const previous = activeDefuses.get(player)
    if (previous?.active) recordDefuse({ ...previous, t: time, active: false })
  }
  const recordedHits: { victim: number | undefined; tick: number; hit: BloodHit }[] = []
  const fallbackHits: { victim: number; tick: number; hit: BloodHit }[] = []
  const recordingGame = {
    ...game,
    stringTableEntry(_p: Source1Parser, table: string, index: number, key: string) {
      if (table === 'EffectDispatch') effectNames.set(index, key.toLowerCase())
    },
    tempEntities(p: Source1Parser, data: BitReader, count: number) {
      game.tempEntities(p, data, count, bursts, (parser, entity, t) => {
        const v = entity.v
        // Effect index zero is omitted by delta encoding; resolve its name
        // from the recording rather than assuming a fixed effect index.
        if (effectNames.get(Number(v['m_EffectData.m_iEffectName'] ?? 0)) !== 'csblood') return
        const component = (axis: number) => Number(v[`m_EffectData.m_vOrigin[${axis}]`] ?? 0)
        const pos: [number, number, number] = [component(0), component(1), component(2)]
        if (!pos.every(Number.isFinite)) return
        const slot = Number(v['m_EffectData.entindex']) - 1
        const victim = Number.isInteger(slot) && slot >= 0 ? slotPlayer(parser, slot) : undefined
        const hit = { t, pos, victim }
        recordedHits.push({ victim, tick: parser.b.tick, hit })
        bloodHits.push(hit)
      })
    },
  }
  const lastBloodByVictim = new Map<number, { tick: number; hit: BloodHit }>()
  const engine = createSource1Engine([{
    ...recordingGame,
    gameEvent(p, name, data) {
      cssGame.gameEvent?.(p, name, data)
      if (name === 'bomb_planted') { plantedAt = p.b.t; bombResolved = false }
      else if (name === 'round_start') { plantedAt = undefined; serverTimeOffset = undefined; bombResolved = false; nativeDefusing.clear() }
      else if (['bomb_defused', 'bomb_exploded', 'round_end'].includes(name)) bombResolved = true
      const actor = userPlayer(p, data.userid)
      if (name === 'bomb_begindefuse' && actor !== undefined) {
        for (const player of activeDefuses.keys()) endDefuse(player, p.b.t)
        const duration = data.haskit === true || data.haskit === 1 ? 5 : data.haskit === false || data.haskit === 0 ? 10 : undefined
        recordDefuse({ t: p.b.t, player: actor, startedAt: p.b.t, active: true, duration })
      } else if ((name === 'bomb_abortdefuse' || name === 'player_death' || name === 'player_disconnect') && actor !== undefined) {
        endDefuse(actor, p.b.t)
      } else if (['bomb_defused', 'bomb_exploded', 'round_start', 'round_end'].includes(name)) {
        for (const player of activeDefuses.keys()) endDefuse(player, p.b.t)
      }
      const hurt = name === 'player_hurt' && Number(data.dmg_health) > 0
      const death = name === 'player_death'
      if (!hurt && !death) return
      const weapon = String(data.weapon ?? '').toLowerCase().replace(/^weapon_/, '')
      if (!weapon || /knife|grenade|flashbang|smoke|world|trigger|c4|fall/.test(weapon)) return
      const hitgroup = String(data.hitgroup).trim().toLowerCase()
      const head = hurt ? hitgroup === '1' || hitgroup === 'head' : data.headshot === true || Number(data.headshot) === 1
      const neck = hurt && (hitgroup === '8' || hitgroup === 'neck')
      const stomach = hitgroup === '3' || hitgroup === 'stomach'
      const leg = ['6', '7', 'leftleg', 'rightleg'].includes(hitgroup)
      const victim = userPlayer(p, data.userid)
      const pos = p.b.pos(victim)
      if (victim === undefined || !pos?.every(Number.isFinite) || pos.every(v => v === 0)) return
      const crouched = (p.b.state(victim).flags & PF.Ducking) !== 0
      // Game events supply a hitgroup, not an exact impact coordinate.
      // Use body-region heights only when the native blood effect is absent.
      pos[2] += head ? (crouched ? 47 : 64) : neck ? (crouched ? 41 : 58)
        : leg ? (crouched ? 12 : 20) : stomach ? (crouched ? 25 : 36) : (crouched ? 33 : 48)
      const prior = lastBloodByVictim.get(victim)
      if (prior?.tick === p.b.tick) {
        if (hurt) {
          prior.hit.pos = pos
        }
        return
      }
      const hit = { t: p.b.t, pos, victim }
      lastBloodByVictim.set(victim, { tick: p.b.tick, hit })
      fallbackHits.push({ victim, tick: p.b.tick, hit })
    },
    watch(cls) {
      if (cls.name === 'CPlantedC4') return { m_vecOrigin: 'bombPosition', m_angRotation: 'bombAngles', 'm_angRotation[0]': 'bombPitch',
        'm_angRotation[1]': 'bombYaw', 'm_angRotation[2]': 'bombRoll', m_bBombTicking: 'bombTicking', m_bBombDefused: 'bombDefused',
        m_flTimerLength: 'bombTimerLength', m_flC4Blow: 'bombBlow', m_flDefuseLength: 'defuseLength', m_flDefuseCountDown: 'defuseCountdown' }
      const watched = game.watch(cls)
      return cls.name === 'CCSPlayer' ? { ...watched, m_iFOV: 'fov', m_iDefaultFOV: 'defaultFov',
        m_bIsDefusing: 'isDefusing', m_iProgressBarDuration: 'progressDuration', m_flProgressBarStartTime: 'progressStart' } : watched
    },
    beforeSample(p) {
      cssGame.beforeSample?.(p)
      let nativeDefuseDuration: number | undefined
      let nativeDefuseEnd: number | undefined
      for (const entity of p.entities) {
        if (!entity || entity.dormant || entity.cls.name !== 'CPlantedC4') continue
        const active = entity.v.bombDefused ? false : entity.v.bombTicking === undefined ? undefined : !!entity.v.bombTicking
        const length = Number(entity.v.bombTimerLength)
        const timerLength = Number.isFinite(length) && length > 0 ? length : undefined
        const timer = bombTimers.at(-1)
        if (!timer || timer.active !== active || timer.timerLength !== timerLength || p.b.t - timer.t > 1)
          bombTimers.push({ t: p.b.t, active, timerLength })
        const blow = Number(entity.v.bombBlow), countdown = Number(entity.v.defuseCountdown), duration = Number(entity.v.defuseLength)
        if (plantedAt !== undefined && timerLength !== undefined && Number.isFinite(blow))
          serverTimeOffset = blow - timerLength - plantedAt
        // Difference the two native server deadlines before rebasing to replay time.
        // The server's absolute clock need not share the demo's zero point.
        if (plantedAt !== undefined && timerLength !== undefined && Number.isFinite(blow) && Number.isFinite(countdown)
          && Number.isFinite(duration) && duration > 0 && countdown > 0) {
          const endsAt = plantedAt + timerLength + countdown - blow
          nativeDefuseDuration = duration
          nativeDefuseEnd = endsAt
          for (const attempt of activeDefuses.values()) {
            if (attempt.active && endsAt > attempt.startedAt &&
              (attempt.duration !== duration || attempt.endsAt !== endsAt))
              recordDefuse({ ...attempt, t: p.b.t, duration, endsAt })
          }
        }
        const pos = entity.v.bombPosition
        if (!Array.isArray(pos) || pos.length < 3 || !pos.every(Number.isFinite)) continue
        const rotation = entity.v.bombAngles
        const angles: [number, number, number] = Array.isArray(rotation)
          ? [Number(rotation[0]), Number(rotation[1]), Number(rotation[2])]
          : [Number(entity.v.bombPitch ?? 0), Number(entity.v.bombYaw ?? 0), Number(entity.v.bombRoll ?? 0)]
        const previous = bombs.at(-1)
        if (!previous || previous.pos.some((v, i) => v !== pos[i]) || previous.active !== active
          || previous.timerLength !== timerLength || angles.some((v, i) => v !== previous.angles?.[i]) || p.b.t - previous.t > 1) {
          bombs.push({ t: p.b.t, pos: [pos[0], pos[1], pos[2]], angles, active, timerLength })
        }
      }
      for (let slot = 0; slot < p.maxClients; slot++) {
        const e = p.entities[slot + 1]
        if (!e || e.dormant || e.cls.name !== 'CCSPlayer') continue
        const id = slotPlayer(p, slot)
        if (id === undefined) continue
        const defuse = activeDefuses.get(id)
        if (!bombResolved && e.v.isDefusing && (p.b.state(id).flags & PF.Alive) !== 0) {
          nativeDefusing.add(id)
          const progressDuration = Number(e.v.progressDuration), rawStart = Number(e.v.progressStart)
          const duration = Number.isFinite(progressDuration) && progressDuration > 0 ? progressDuration : nativeDefuseDuration ?? defuse?.duration
          const mappedStart = serverTimeOffset !== undefined && Number.isFinite(rawStart) && rawStart > 0 ? rawStart - serverTimeOffset : undefined
          const startedAt = mappedStart ?? (nativeDefuseEnd !== undefined && duration !== undefined ? nativeDefuseEnd - duration : defuse?.startedAt)
          const endsAt = nativeDefuseEnd ?? (startedAt !== undefined && duration !== undefined ? startedAt + duration : undefined)
          const knownDuration = startedAt === undefined ? undefined : duration
          if (!defuse?.active || defuse.duration !== knownDuration || defuse.endsAt !== endsAt ||
            startedAt !== undefined && defuse.startedAt !== startedAt)
            recordDefuse({ t: p.b.t, player: id, startedAt: startedAt ?? p.b.t, active: true, duration: knownDuration, endsAt })
        } else if (e.v.isDefusing !== undefined && !e.v.isDefusing && nativeDefusing.delete(id)) {
          // A baseline false value cannot cancel an event before any positive native sample.
          endDefuse(id, p.b.t)
        }
        if (e.v.fov === undefined) continue
        const fov = Number(e.v.fov) || Number(e.v.defaultFov) || 90
        if (!Number.isFinite(fov) || fov < 1 || fov > 179) continue
        const history = views[id] ??= []
        if (history.at(-1)?.fov !== fov) history.push({ t: p.b.t, fov })
      }
    },
  }])
  return {
    ...engine,
    parse(...args: Parameters<typeof engine.parse>) {
      const replay = engine.parse(...args)
      // Native impacts retain every pellet and take precedence over the
      // approximate hurt/death fallback, regardless of packet ordering.
      for (const fallback of fallbackHits) {
        const native = recordedHits.filter(recorded => recorded.victim === fallback.victim && recorded.tick === fallback.tick)
        if (!native.length) bloodHits.push(fallback.hit)
      }
      bloodHits.sort((a, b) => a.t - b.t)
      return replay
    },
  }
}

export const cssReplayEngine = createSource1Engine([game])
