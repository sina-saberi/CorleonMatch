import { Group, MathUtils } from 'three'
import type { Match } from './replay'

// Entity state supplies placement and ticking/defused state. Events close the
// lifetime when a recording stops updating a resolved bomb entity.
export function plantedBombAt(match: Match, time: number) {
  const start = match.rounds.findLast(round => round.start <= time)?.start ?? 0
  const bomb = match.bombs.findLast(value => value.t >= start && value.t <= time)
  if (!bomb || bomb.active === false) return undefined
  const plant = match.events.findLast(e => e.t >= start && e.t <= time && e.type === 'bomb' && e.action === 'planted')
  if (bomb.active === undefined && !plant) return undefined
  const plantedAt = plant?.t ?? match.bombs.find(value => value.t >= start && value.t <= time)?.t ?? bomb.t
  if (match.events.some(e => e.t >= plantedAt && e.t <= time && e.type === 'bomb'
    && (e.action === 'defused' || e.action === 'exploded'))) return undefined
  // CS:S can omit bomb_exploded. Its exact C4 explosion packet still closes
  // the visual lifetime; small HE effects beside the bomb do not remove it.
  if (match.bursts.some(e => e.kind === 'explosion' && e.radius >= 1750 && e.t >= plantedAt && e.t <= time
    && Math.hypot(e.pos[0] - bomb.pos[0], e.pos[1] - bomb.pos[1], e.pos[2] - bomb.pos[2]) < 32)) return undefined
  return bomb
}

export class PlantedBomb {
  readonly root = new Group()

  setPack(pack?: Group) {
    // Meshes/materials belong to the imported pack and are disposed by Stage.
    this.root.clear()
    this.root.visible = false
    const template = pack?.getObjectByName('css_planted_c4')
    if (!template) return
    const model = template.clone(true)
    model.rotation.x = Math.PI / 2
    this.root.add(model)
  }

  update(match: Match, time: number) {
    const bomb = plantedBombAt(match, time)
    this.root.visible = !!bomb && this.root.children.length > 0
    if (!bomb) return
    this.root.position.set(...bomb.pos)
    const [pitch, yaw, roll] = bomb.angles ?? [0, 0, 0]
    this.root.rotation.set(MathUtils.degToRad(roll), MathUtils.degToRad(pitch), MathUtils.degToRad(yaw), 'ZYX')
  }
}
