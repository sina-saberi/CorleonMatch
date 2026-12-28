import type { BitReader } from '@gdrjs/core'
import { cssGame } from '@gdrjs/css'
import { createSource1Engine, slotPlayer, type Entity, type Source1Parser } from '@gdrjs/source1'

// CS:S sends firing effects as CTEFireBullets, not weapon_fire game events.
// GDR still owns demo framing, class tables, property decoding and player IDs.
const game = {
  ...cssGame,
  watch(cls: Entity['cls']) {
    if (cls.name === 'CTEFireBullets') return Object.fromEntries(cls.props.map(p => [p.name, p.name]))
    return cssGame.watch(cls)
  },
  tempEntities(p: Source1Parser, data: BitReader, count: number) {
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
      p.b.warn('Temporary firing effects could not be decoded: ' + String(error))
    }
  },
}

export const cssReplayEngine = createSource1Engine([game])
