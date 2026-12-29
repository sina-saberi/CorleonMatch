import * as T from 'three'
import { clone } from 'three/examples/jsm/utils/SkeletonUtils.js'
import { firingAge, isScoped, knifeAttack, modelKey, recoil } from './gear'
import type { Pose } from './replay'

// Original first-person meshes include their hands and authored camera offsets.
// This separate pass keeps them clear of walls and independent of world FOV.
export class FirstPerson {
  private scene = new T.Scene()
  private camera = new T.PerspectiveCamera(60, 1, 0.1, 512)
  private mount = new T.Group()
  private items = new Map<string, T.Object3D>()
  private rests = new Map<T.Object3D, T.Vector3>()
  private equipped?: T.Object3D
  private muzzle?: T.Object3D
  private key = ''
  private pack?: T.Group
  private knifeMixer?: T.AnimationMixer
  private knifeActions = new Map<string, T.AnimationAction>()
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
    this.knifeMixer?.stopAllAction()
    if (this.knifeMixer) this.knifeMixer.uncacheRoot(this.knifeMixer.getRoot())
    for (const item of this.items.values()) item.traverse(node => { if (node instanceof T.SkinnedMesh) node.skeleton.dispose() })
    this.knifeMixer = undefined
    this.knifeActions.clear()
    this.mount.clear()
    this.items.clear()
    this.rests.clear()
    this.equipped = this.muzzle = undefined
    this.key = ''
    this.pack = pack
  }

  draw(renderer: T.WebGLRenderer, aspect: number, pose?: Pose) {
    if (!pose || pose.death !== undefined || isScoped(pose)) return
    const throwItem = pose.throwing && ({ he: 'hegrenade', flash: 'flashbang', smoke: 'smokegrenade', molotov: '', decoy: '' }[pose.throwing.kind])
    let key = modelKey(throwItem || pose.item || pose.shot?.item || '', pose.team)
    if (key === 'knife_ct') key = 'knife_t'
    if (this.key !== key) {
      this.key = key
      if (this.equipped) this.equipped.visible = false
      this.equipped = this.items.get(key)
      if (!this.equipped) {
        const source = this.pack?.getObjectByName('css_view_' + key)
        if (source?.userData.firstPerson) {
          this.equipped = source.userData.animatedKnife ? clone(source) : source.clone(true)
          if (source.userData.animatedKnife) {
            this.knifeMixer = new T.AnimationMixer(this.equipped)
            for (const clip of this.pack?.animations ?? []) if (clip.name.startsWith('knife_')) {
              const action = this.knifeMixer.clipAction(clip)
              action.setLoop(T.LoopOnce, 1)
              action.clampWhenFinished = true
              this.knifeActions.set(clip.name, action)
            }
          }
          for (const child of this.equipped.children) if (child.userData.viewHand || key === 'elite' && child.userData.cosmeticFlash) this.rests.set(child, child.position.clone())
          this.mount.add(this.equipped)
          this.items.set(key, this.equipped)
        }
      }
      this.muzzle = this.equipped?.children.find(n => n.userData.cosmeticFlash)
    }
    if (!this.equipped) return
    this.equipped.visible = pose.throwAge === undefined || pose.throwAge < 0
    const hand = (pose.shot?.ordinal ?? 0) % 2 ? 'l' : 'r'
    this.muzzle = this.equipped.children.find(n => n.userData.cosmeticFlash && (key !== 'elite' || (n.userData.hand ?? 'r') === hand))
    const response = recoil(pose)
    for (const child of this.equipped.children) {
      const rest = this.rests.get(child)
      if (rest) { child.position.copy(rest); if ((child.userData.viewHand ?? child.userData.hand) === hand) child.position.x -= 1.8 * response }
    }
    const kick = key === 'elite' ? 0 : response
    this.mount.position.set(0, 0.5 * kick, 1.8 * kick)
    this.mount.rotation.set(0.035 * kick, Math.PI / 2, 0)
    const attack = knifeAttack(pose)
    if (key === 'knife_t' && this.knifeMixer) {
      this.knifeMixer.stopAllAction()
      const name = !attack ? 'knife_idle' : attack.kind === 'stab' ? 'knife_stab' : 'knife_slash_' + (attack.ordinal % 2 + 1)
      const action = this.knifeActions.get(name)
      if (action) {
        action.reset().play()
        action.time = Math.min(attack?.age ?? 0, action.getClip().duration)
        this.knifeMixer.update(0)
      }
    } else if (attack) {
      // Older baked packs retain a distinct seekable motion until rebuilt.
      const amount = Math.sin(Math.PI * Math.min(1, attack.age / 0.6))
      const side = attack.ordinal % 2 ? -1 : 1
      if (attack.kind === 'stab') this.mount.position.z -= 12 * amount
      else { this.mount.position.x += side * 9 * amount; this.mount.rotation.z += side * 0.7 * amount }
    }
    if (pose.throwing) {
      const age = (pose.throwAge ?? 0) + 0.18
      // Baked idle view meshes have no rig: a brief visual release gesture.
      // The authored third-person clip remains independent of this fallback.
      this.mount.position.y -= Math.sin(Math.min(1, Math.max(0, age / 0.35)) * Math.PI) * 5
    }
    this.scene.updateMatrixWorld(true)
    const age = firingAge(pose)
    const firing = !!this.muzzle && age !== undefined && age >= 0 && age < 0.09
    this.flash.visible = this.streak.visible = firing
    if (firing && age !== undefined) {
      const start = this.muzzle!.getWorldPosition(new T.Vector3())
      const direction = this.muzzle!.userData.attachmentDirection
        ? new T.Vector3(1, 0, 0).transformDirection(this.muzzle!.matrixWorld)
        : new T.Vector3(0, 0, -512).sub(start).normalize()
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
