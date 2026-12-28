import * as T from 'three'
import { firingAge, modelKey, recoil } from './gear'
import type { Pose } from './replay'

// Original first-person meshes include their hands and authored camera offsets.
// This separate pass keeps them clear of walls and independent of world FOV.
export class FirstPerson {
  private scene = new T.Scene()
  private camera = new T.PerspectiveCamera(60, 1, 0.1, 512)
  private mount = new T.Group()
  private items = new Map<string, T.Object3D>()
  private equipped?: T.Object3D
  private muzzle?: T.Object3D
  private key = ''
  private pack?: T.Group
  private flash = new T.Mesh(new T.OctahedronGeometry(1), new T.MeshBasicMaterial({
    color: 0xffdf95, transparent: true, depthWrite: false, blending: T.AdditiveBlending,
  }))
  private streak = new T.Line(new T.BufferGeometry().setFromPoints([new T.Vector3(), new T.Vector3()]),
    new T.LineBasicMaterial({ color: 0xffdf95, transparent: true, depthWrite: false }))

  constructor() {
    const light = new T.DirectionalLight(0xffecd4, 2)
    light.position.set(-1, 3, 2)
    this.scene.add(this.mount, light, new T.HemisphereLight(0xe4f2ff, 0x777777, 2))
    this.mount.rotation.y = Math.PI / 2
    this.mount.scale.z = -1
    this.scene.add(this.flash, this.streak)
  }

  setPack(pack?: T.Group) {
    this.mount.clear()
    this.items.clear()
    this.equipped = this.muzzle = undefined
    this.key = ''
    this.pack = pack
  }

  draw(renderer: T.WebGLRenderer, aspect: number, pose?: Pose) {
    if (!pose || pose.death !== undefined) return
    let key = modelKey(pose.item || pose.shot?.item || '', pose.team)
    if (key === 'knife_ct') key = 'knife_t'
    if (this.key !== key) {
      this.key = key
      if (this.equipped) this.equipped.visible = false
      this.equipped = this.items.get(key)
      if (!this.equipped) {
        const source = this.pack?.getObjectByName('css_view_' + key)
        if (source?.userData.firstPerson) {
          this.equipped = source.clone(true)
          this.mount.add(this.equipped)
          this.items.set(key, this.equipped)
        }
      }
      this.muzzle = this.equipped?.children.find(n => n.userData.cosmeticFlash)
    }
    if (!this.equipped) return
    this.equipped.visible = true
    const kick = recoil(pose)
    this.mount.position.set(0, 0.5 * kick, 1.8 * kick)
    this.mount.rotation.set(0.035 * kick, Math.PI / 2, 0)
    this.scene.updateMatrixWorld(true)
    const age = firingAge(pose)
    const firing = !!this.muzzle && age !== undefined && age >= 0 && age < 0.09
    this.flash.visible = this.streak.visible = firing
    if (firing && age !== undefined) {
      const start = this.muzzle!.getWorldPosition(new T.Vector3())
      const direction = new T.Vector3(0, 0, -512).sub(start).normalize()
      this.flash.position.copy(start)
      this.flash.scale.set(0.65, 0.65, 1.8)
      this.flash.material.opacity = 1 - age / 0.09
      // A short muzzle streak conveys firing without inventing an impact/hit.
      const end = start.clone().addScaledVector(direction, 18 + age * 160)
      const positions = this.streak.geometry.getAttribute('position')
      positions.setXYZ(0, start.x, start.y, start.z)
      positions.setXYZ(1, end.x, end.y, end.z)
      positions.needsUpdate = true
      this.streak.geometry.computeBoundingSphere()
      this.streak.material.opacity = 1 - age / 0.09
    }
    this.camera.aspect = aspect
    this.camera.updateProjectionMatrix()
    const autoClear = renderer.autoClear
    try {
      renderer.autoClear = false
      renderer.clearDepth()
      renderer.render(this.scene, this.camera)
    } finally {
      renderer.autoClear = autoClear
    }
  }

  dispose() {
    this.setPack()
    this.flash.geometry.dispose()
    this.flash.material.dispose()
    this.streak.geometry.dispose()
    this.streak.material.dispose()
  }
}
