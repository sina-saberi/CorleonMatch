import {
  AnimationClip, AnimationMixer, AnimationUtils, MathUtils, SkinnedMesh,
  type AnimationAction, type Group,
} from 'three'
import { clone } from 'three/examples/jsm/utils/SkeletonUtils.js'
import type { Pose } from './replay'
import { wardrobe } from './gear'

const armTrack = /(?:Spine|Neck|Head|_[LR]_(?:Clavicle|UpperArm|Forearm|Hand|Wrist|Ulna|Finger)|weapon_bone)/i

// Blender samples every node when exporting an action. Mask the partial sequences
// so their unused reference-pose tracks cannot override a stride or the pelvis.
export function actorClips(source: AnimationClip[]) {
  const clips = new Map<string, AnimationClip>()
  const layered = source.some(c => c.name.startsWith('hold_'))
  for (const clip of source) {
    const name = clip.name.toLowerCase().replace(/^reconstructed_/, '')
    if (name.startsWith('fire')) {
      const delta = AnimationUtils.makeClipAdditive(clip.clone())
      delta.tracks = delta.tracks.filter(t => !t.name.endsWith('.scale') && !/Pelvis/i.test(t.name))
      clips.set(name, delta)
    } else if (layered && name !== 'death') {
      const upper = name.startsWith('hold_')
      const tracks = clip.tracks.filter(t => armTrack.test(t.name) === upper)
      clips.set(name, new AnimationClip(name, clip.duration, tracks))
      if (name === 'idle') {
        clips.set('neutral', new AnimationClip('neutral', clip.duration, clip.tracks.filter(t => armTrack.test(t.name))))
      }
    } else clips.set(name, clip)
  }
  return clips
}

type Clips = ReturnType<typeof actorClips>

export function createActor(template: Group, team: number, clips: Clips, gear?: Group) {
  const root = clone(template)
  root.visible = true
  const held = wardrobe(root, team, gear)
  const mixer = new AnimationMixer(root)
  const actions = new Map<string, AnimationAction>()
  let active: AnimationAction[] = []

  // Set action-local time and blend weight directly. Scheduled fades depend on
  // playback history and would leave different weights after a seek.
  function play(name: string, seconds: number, weight = 1) {
    const clip = clips.get(name)
    if (!clip || weight <= 0) return
    let action = actions.get(name)
    if (!action) {
      action = mixer.clipAction(clip).play()
      actions.set(name, action)
    }
    action.enabled = true
    action.time = MathUtils.clamp(seconds, 0, Math.max(0, clip.duration - 0.00001))
    action.setEffectiveWeight(weight)
    active.push(action)
  }

  function move(label: string, low: boolean, weight: number, pose: Pose, time: number) {
    const state = low ? (label === 'idle' ? 'crouch' : label.replace(/^(walk|run)/, 'duck')) : label
    let name = state
    if (!clips.has(name)) name = low && clips.has('crouch') ? 'crouch' : label.startsWith('walk') ? 'run' : 'idle'
    if (!clips.has(name)) name = 'idle'
    const length = clips.get(name)?.duration ?? 1
    const cycle = name === 'idle' || name === 'crouch' ? time % length : (pose.phase % 1) * length
    play(name, cycle, weight)
  }

  function animate(pose: Pose, time: number) {
    for (const previous of active) previous.enabled = false
    active = []
    const { profile, age } = held.update(pose)
    const dying = pose.death !== undefined && clips.has('death')
    const deathWeight = dying ? MathUtils.smoothstep(pose.death!, 0, 0.45) : 0
    const live = 1 - deathWeight
    const fade = MathUtils.smoothstep(pose.sinceSample, 0, 0.0625)
    const change = pose.state !== pose.lastState || pose.crouched !== pose.priorCrouch
    let ground = live
    if (clips.has('jump') && (pose.airborne !== undefined || pose.landing !== undefined)) {
      const duration = clips.get('jump')!.duration
      const airborne = pose.airborne !== undefined
      const t = airborne ? Math.min(duration * 0.6, pose.airborne!) : duration * 0.6 + pose.landing!
      const weight = airborne ? MathUtils.smoothstep(t, 0, 0.065) : 1 - MathUtils.smoothstep(t, duration * 0.6, duration)
      play('jump', t, weight * live)
      ground *= 1 - weight
    }
    if (change && fade < 1) move(pose.lastState, pose.priorCrouch, (1 - fade) * ground, pose, time)
    move(pose.state, pose.crouched, (change ? fade : 1) * ground, pose, time)
    // The full legacy death sequence includes an upright arms-up gesture.
    // Blend directly into its authored fallen pose for a short visible collapse.
    if (dying) play('death', clips.get('death')!.duration, deathWeight)

    const hold = 'hold_' + profile
    const upper = clips.has(hold) ? hold : 'neutral'
    play(upper, time % (clips.get(upper)?.duration || 1), live)
    if (age !== undefined) {
      const layer = profile === 'pistol' || profile === 'elites' ? 'fire_small' : pose.crouched ? 'fire_low' : 'fire'
      play(layer, age, 1 - MathUtils.smoothstep(age, 0.23, 0.34))
    }
    mixer.update(0)
    root.scale.z = pose.crouched && !clips.has('crouch') ? 0.73 : 1
  }

  function remove() {
    held.dispose()
    mixer.stopAllAction()
    mixer.uncacheRoot(root)
    root.traverse(node => {
      if (node instanceof SkinnedMesh) node.skeleton.dispose()
    })
    root.removeFromParent()
  }
  return { root, team, animate, remove }
}
