import { Group, MathUtils } from 'three'
import type { Match } from './replay'
import { plantedBombAt } from './bomb-state'
export { plantedBombAt } from './bomb-state'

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
