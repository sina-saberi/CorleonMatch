import { MathUtils, PropertyBinding, Quaternion, Vector3, type Object3D } from 'three'

function rotateWorld(joint: Object3D, rotation: Quaternion) {
  const world = joint.getWorldQuaternion(new Quaternion()).premultiply(rotation)
  const parent = joint.parent?.getWorldQuaternion(new Quaternion()) ?? new Quaternion()
  joint.quaternion.copy(parent.invert().multiply(world))
  joint.updateWorldMatrix(false, true)
}

// Source's weapon_bone_RHand/LHand helpers are the authored IK targets.
// Keep the sampled elbow bend and bone lengths while reaching those targets;
// do not substitute per-weapon hand offsets or move the weapon to fit a bad pose.
export function createArmIK(root: Object3D) {
  const named = (name: string) => root.getObjectByName(PropertyBinding.sanitizeNodeName('ValveBiped.' + name))
  const arms = ['R', 'L'].flatMap(side => {
    const upper = named('Bip01_' + side + '_UpperArm'), lower = named('Bip01_' + side + '_Forearm')
    const clavicle = named('Bip01_' + side + '_Clavicle')
    const hand = named('Bip01_' + side + '_Hand'), target = named('weapon_bone_' + side + 'Hand')
    return upper && lower && hand && target ? [{ upper, lower, hand, target, clavicle }] : []
  })
  const originals = new Map<Object3D, Quaternion>()
  const restore = () => {
    // AnimationMixer caches unchanged values. Restore its sampled pose before
    // the next evaluation so IK never becomes the input to a later replay frame.
    for (const [joint, rotation] of originals) joint.quaternion.copy(rotation)
    originals.clear()
  }
  const solve = () => {
    for (const { upper, lower, hand, clavicle } of arms) {
      for (const joint of [upper, lower, hand, clavicle]) if (joint) originals.set(joint, joint.quaternion.clone())
    }
    root.updateWorldMatrix(true, true)
    for (const { upper, lower, hand, target, clavicle } of arms) {
      // A small clavicle adjustment supplies the shoulder reach that
      // Source's IK normally provides, without stretching forearm/upper-arm bones.
      if (clavicle && upper.parent === clavicle) {
        const origin = clavicle.getWorldPosition(new Vector3()), shoulder = upper.getWorldPosition(new Vector3())
        const elbow = lower.getWorldPosition(new Vector3()), wrist = hand.getWorldPosition(new Vector3())
        const goal = target.getWorldPosition(new Vector3()), reach = shoulder.distanceTo(elbow) + elbow.distanceTo(wrist) - 0.001
        const arm = shoulder.clone().sub(origin), toward = goal.clone().sub(origin)
        const length = arm.length(), distance = toward.length()
        if (shoulder.distanceTo(goal) > reach && length > 0.001 && distance > 0.001) {
          arm.divideScalar(length); toward.divideScalar(distance)
          const cosine = MathUtils.clamp((length * length + distance * distance - reach * reach) / (2 * length * distance), -1, 1)
          const turn = Math.max(0, Math.acos(MathUtils.clamp(arm.dot(toward), -1, 1)) - Math.acos(cosine))
          const axis = new Vector3().crossVectors(arm, toward)
          if (axis.lengthSq() > 0.000001 && turn > 0) rotateWorld(clavicle, new Quaternion().setFromAxisAngle(axis.normalize(), turn))
        }
      }
      const shoulder = upper.getWorldPosition(new Vector3()), elbow = lower.getWorldPosition(new Vector3())
      const wrist = hand.getWorldPosition(new Vector3()), goal = target.getWorldPosition(new Vector3())
      const a = shoulder.distanceTo(elbow), b = elbow.distanceTo(wrist)
      const axis = goal.clone().sub(shoulder), distance = axis.length()
      if (a < 0.001 || b < 0.001 || distance < 0.001) continue
      axis.divideScalar(distance)
      const reach = MathUtils.clamp(distance, Math.abs(a - b) + 0.0001, a + b - 0.0001)
      const cosine = MathUtils.clamp((a * a + reach * reach - b * b) / (2 * a * reach), -1, 1)
      const bend = elbow.clone().sub(shoulder)
      bend.addScaledVector(axis, -bend.dot(axis))
      if (bend.lengthSq() < 0.000001) bend.crossVectors(axis, Math.abs(axis.z) < 0.9 ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0))
      bend.normalize()
      const desiredElbow = shoulder.clone().addScaledVector(axis, a * cosine)
        .addScaledVector(bend, a * Math.sqrt(1 - cosine * cosine))
      rotateWorld(upper, new Quaternion().setFromUnitVectors(elbow.sub(shoulder).normalize(), desiredElbow.sub(shoulder).normalize()))
      const currentElbow = lower.getWorldPosition(new Vector3()), currentHand = hand.getWorldPosition(new Vector3())
      rotateWorld(lower, new Quaternion().setFromUnitVectors(currentHand.sub(currentElbow).normalize(), goal.sub(currentElbow).normalize()))
      const world = target.getWorldQuaternion(new Quaternion())
      const parent = hand.parent?.getWorldQuaternion(new Quaternion()) ?? new Quaternion()
      hand.quaternion.copy(parent.invert().multiply(world))
      hand.updateWorldMatrix(false, true)
    }
  }
  return { restore, solve }
}
