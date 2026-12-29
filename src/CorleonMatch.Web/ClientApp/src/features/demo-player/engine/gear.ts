import {
  AdditiveBlending, Bone, Mesh, MeshBasicMaterial, OctahedronGeometry,
  PropertyBinding, type Group, type Object3D,
} from 'three'
import type { Pose } from './replay'

export function modelKey(value: string, team: number) {
  const id = value.trim().toLowerCase().replace(/^weapon_/, '')
  if (id === 'knife') return team === 2 ? 'knife_t' : 'knife_ct'
  if (id === 'mp5navy') return 'mp5'
  if (id === 'glock18') return 'glock'
  return id
}

export function isSniper(item: string) {
  return /^(?:weapon_)?(awp|scout|g3sg1|sg550)$/i.test(item.trim())
}

export function isScoped(pose: Pose) {
  return pose.fov !== undefined && pose.fov < 60 && isSniper(pose.item)
}

const firearms = new Set(['ak47', 'aug', 'awp', 'deagle', 'elite', 'famas', 'fiveseven',
  'g3sg1', 'galil', 'glock', 'm249', 'm3', 'm4a1', 'mac10', 'mp5', 'p228', 'p90',
  'scout', 'sg550', 'sg552', 'tmp', 'ump45', 'usp', 'xm1014'])

export function firingAge(pose: Pose) {
  const key = modelKey(pose.item || pose.shot?.item || '', pose.team)
  return pose.death === undefined && pose.shot && firearms.has(key)
    && modelKey(pose.shot.item, pose.team) === key ? pose.shot.age : undefined
}

export function recoil(pose: Pose | undefined) {
  const age = pose && firingAge(pose)
  if (age === undefined || age < 0 || age > 0.22) return 0
  // Absolute demo time makes pause, reverse seeking and speed changes agree.
  return Math.sin(Math.min(1, age / 0.035) * Math.PI / 2) * Math.pow(1 - age / 0.22, 2)
}

export function knifeAttack(pose: Pose) {
  const key = modelKey(pose.item || pose.shot?.item || '', pose.team)
  const shot = pose.shot
  if (pose.death !== undefined || !key.startsWith('knife_') || !shot?.knife || shot.age < 0 || shot.age >= 1.5) return undefined
  return { kind: shot.knife, age: shot.age, ordinal: shot.ordinal }
}

export function wardrobe(root: Object3D, team: number, pack?: Group) {
  const bones = new Map<string, Bone>()
  root.traverse(node => {
    if (node instanceof Bone) bones.set(node.name, node)
  })

  // Instances share the imported meshes/materials, but each belongs to one cloned skeleton.
  const items = new Map<string, Object3D>()
  const flash = new Mesh(new OctahedronGeometry(1), new MeshBasicMaterial({
    color: 0xffdf95, transparent: true, depthWrite: false, blending: AdditiveBlending,
  }))
  flash.frustumCulled = false
  let equipped: Object3D | undefined
  let effect: Object3D | undefined
  let companion: Object3D | undefined
  let lastKey = ''

  function equip(key: string) {
    if (lastKey === key) return
    lastKey = key
    if (equipped) equipped.visible = false
    if (companion) companion.visible = false
    companion = undefined
    effect = undefined
    equipped = items.get(key)
    if (!equipped && key) {
      const source = pack?.getObjectByProperty('name', 'css_' + key)
      if (!source || source.userData.asset !== key || typeof source.userData.socket !== 'string') return
      const socket = bones.get(PropertyBinding.sanitizeNodeName(source.userData.socket))
      if (!socket) return
      equipped = source.clone()
      // glTF skeletal joints preserve Source bone-local axes; imported mesh
      // coordinates are Y-up. Convert geometry once into that socket frame.
      equipped.rotation.x = Math.PI / 2
      socket.add(equipped)
      items.set(key, equipped)
    }
    if (!equipped) return
    equipped.visible = true
    effect = equipped.children.find(child => child.userData.cosmeticFlash)
    if (key === 'elite') {
      companion = items.get('elite_left')
      if (!companion) {
        const source = pack?.getObjectByName('css_elite_left')
        const socket = typeof source?.userData.socket === 'string' ? bones.get(PropertyBinding.sanitizeNodeName(source.userData.socket)) : undefined
        if (source && socket) {
          companion = source.clone(true)
          companion.rotation.x = Math.PI / 2
          socket.add(companion)
          items.set('elite_left', companion)
        }
      }
      if (companion) companion.visible = true
    }
    effect?.add(flash)
  }

  function update(pose: Pose) {
    const grenade = pose.throwing && ({ he: 'hegrenade', flash: 'flashbang', smoke: 'smokegrenade', molotov: '', decoy: '' }[pose.throwing.kind])
    const recorded = modelKey(grenade || pose.item, team)
    const eventKey = pose.shot && modelKey(pose.shot.item, team)
    const key = recorded || eventKey || ''
    equip(key)
    const profile: string | undefined = equipped?.userData.profile
    if (key === 'elite') {
      const left = (pose.shot?.ordinal ?? 0) % 2 === 1
      effect = (left ? companion : equipped)?.children.find(child => child.userData.cosmeticFlash)
      effect?.add(flash)
    }
    // The grenade leaves the hand at the first recorded projectile sample.
    if (pose.throwAge !== undefined && pose.throwAge >= 0 && equipped) equipped.visible = false
    else if (equipped) equipped.visible = true
    const shot = pose.shot
    const age = shot && eventKey === key && profile && !['gren', 'knife', 'c4'].includes(profile)
      ? shot.age : undefined
    flash.visible = !!effect && age !== undefined && age < 0.075
    if (flash.visible && age !== undefined) {
      const fade = 1 - age / 0.075
      flash.material.opacity = fade
      flash.scale.setScalar(2.5 + 3 * fade)
    }
    return { profile, age }
  }

  function dispose() {
    flash.geometry.dispose()
    flash.material.dispose()
  }
  return { update, dispose }
}
