import type { BloodHit, BombPosition, ViewSample, VisualBurst } from './replay'
import { PF, type BitReader } from '@gdrjs/core'
import { cssGame } from '@gdrjs/css'
import { createSource1Engine, slotPlayer, userPlayer, type Entity, type Source1Parser } from '@gdrjs/source1'

// CS:S sends firing effects as CTEFireBullets, not weapon_fire game events.
// GDR still owns demo framing, class tables, property decoding and player IDs.
const game = {
  ...cssGame,
  watch(cls: Entity['cls']) {
    if (['CTEFireBullets', 'CTEExplosion', 'CTEDynamicLight'].includes(cls.name)) return Object.fromEntries(cls.props.map(p => [p.name, p.name]))
    return cssGame.watch(cls)
  },
  tempEntities(p: Source1Parser, data: BitReader, count: number, bursts: VisualBurst[] = []) {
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
        // A demo can carry both event forms; retain just one visual trigger.
        if (p.b.events.some(e => e.type === 'shot' && e.player === player && Math.abs(e.t - t) < 0.001)) continue
        p.b.event({ type: 'shot', player, weapon, t, tick: p.b.tick, pos: p.b.pos(player) })
      }
    } catch (error) {
      // The payload is a bounded subreader, so other messages remain readable.
      p.b.warn('Temporary visual effects could not be decoded: ' + String(error))
    }
  },
}

// A fresh metadata sink per parse avoids shared state between recordings.
export function createCssReplayEngine(views: ViewSample[][] = [], bombs: BombPosition[] = [], bursts: VisualBurst[] = [], bloodHits: BloodHit[] = []) {
  const recordingGame = { ...game, tempEntities(p: Source1Parser, data: BitReader, count: number) { game.tempEntities(p, data, count, bursts) } }
  const lastBloodByVictim = new Map<number, { tick: number; hit: BloodHit }>()
  return createSource1Engine([{
    ...recordingGame,
    gameEvent(p, name, data) {
      cssGame.gameEvent?.(p, name, data)
      const hurt = name === 'player_hurt' && Number(data.dmg_health) > 0
      const headshotDeath = name === 'player_death' && (data.headshot === true || Number(data.headshot) === 1)
      if (!hurt && !headshotDeath) return
      const hitgroup = String(data.hitgroup).trim().toLowerCase()
      const neck = hurt && (hitgroup === '8' || hitgroup === 'neck')
      if (hurt && !neck && hitgroup !== '1' && hitgroup !== 'head') return
      const victim = userPlayer(p, data.userid)
      const pos = p.b.pos(victim)
      if (victim === undefined || !pos?.every(Number.isFinite) || pos.every(v => v === 0)) return
      const crouched = (p.b.state(victim).flags & PF.Ducking) !== 0
      pos[2] += (crouched ? 47 : 64) - (neck ? 6 : 0)
      const prior = lastBloodByVictim.get(victim)
      if (prior?.tick === p.b.tick) {
        if (hurt) prior.hit.pos = pos
        return
      }
      const hit = { t: p.b.t, pos }
      lastBloodByVictim.set(victim, { tick: p.b.tick, hit })
      bloodHits.push(hit)
    },
    watch(cls) {
      if (cls.name === 'CPlantedC4') return { m_vecOrigin: 'bombPosition', m_angRotation: 'bombAngles', 'm_angRotation[0]': 'bombPitch',
        'm_angRotation[1]': 'bombYaw', 'm_angRotation[2]': 'bombRoll', m_bBombTicking: 'bombTicking', m_bBombDefused: 'bombDefused' }
      const watched = game.watch(cls)
      return cls.name === 'CCSPlayer' ? { ...watched, m_iFOV: 'fov', m_iDefaultFOV: 'defaultFov' } : watched
    },
    beforeSample(p) {
      cssGame.beforeSample?.(p)
      for (const entity of p.entities) {
        if (!entity || entity.dormant || entity.cls.name !== 'CPlantedC4') continue
        const pos = entity.v.bombPosition
        if (!Array.isArray(pos) || pos.length < 3 || !pos.every(Number.isFinite)) continue
        const rotation = entity.v.bombAngles
        const angles: [number, number, number] = Array.isArray(rotation)
          ? [Number(rotation[0]), Number(rotation[1]), Number(rotation[2])]
          : [Number(entity.v.bombPitch ?? 0), Number(entity.v.bombYaw ?? 0), Number(entity.v.bombRoll ?? 0)]
        const active = entity.v.bombDefused ? false : entity.v.bombTicking === undefined ? undefined : !!entity.v.bombTicking
        const previous = bombs.at(-1)
        if (!previous || previous.pos.some((v, i) => v !== pos[i]) || previous.active !== active
          || angles.some((v, i) => v !== previous.angles?.[i]) || p.b.t - previous.t > 1) {
          bombs.push({ t: p.b.t, pos: [pos[0], pos[1], pos[2]], angles, active })
        }
      }
      for (let slot = 0; slot < p.maxClients; slot++) {
        const e = p.entities[slot + 1]
        if (!e || e.dormant || e.cls.name !== 'CCSPlayer') continue
        const id = slotPlayer(p, slot)
        if (id === undefined || e.v.fov === undefined) continue
        const fov = Number(e.v.fov) || Number(e.v.defaultFov) || 90
        if (!Number.isFinite(fov) || fov < 1 || fov > 179) continue
        const history = views[id] ??= []
        if (history.at(-1)?.fov !== fov) history.push({ t: p.b.t, fov })
      }
    },
  }])
}

export const cssReplayEngine = createSource1Engine([game])
