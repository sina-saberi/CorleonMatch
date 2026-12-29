import { MathUtils, PerspectiveCamera, Vector3 } from 'three'
import type { Match, Pose } from './replay'

export type Mode = 'Eyes' | 'Chase' | 'Free'
export type MouseCapture = 'idle' | 'dragging'

// Degrees, derived from absolute replay time so pause and seeking do not
// accumulate rotation. Bound overlapping impacts, including shotgun pellets.
export function hitImpact(match: Pick<Match, 'bloodHits' | 'rounds'>, selected: number, time: number) {
  let pitch = 0, yaw = 0, roll = 0
  const roundStart = match.rounds.findLast(round => round.start <= time)?.start ?? 0
  for (let i = match.bloodHits.length - 1; i >= 0; i--) {
    const hit = match.bloodHits[i], age = time - hit.t
    if (age < 0) continue
    if (age >= 0.42 || hit.t < roundStart) break
    if (hit.victim !== selected) continue
    const envelope = Math.pow(1 - age / 0.42, 2)
    const side = Math.sin(hit.t * 37 + selected * 13) >= 0 ? 1 : -1
    pitch += 3.2 * Math.cos(age * 26) * envelope
    yaw += side * 1.2 * Math.cos(age * 31) * envelope
    roll += side * 2.4 * Math.cos(age * 23) * envelope
  }
  return { pitch: MathUtils.clamp(pitch, -5, 5), yaw: MathUtils.clamp(yaw, -2, 2), roll: MathUtils.clamp(roll, -4, 4) }
}

export class Spectator {
  readonly camera = new PerspectiveCamera(76, 1, 1, 40000)
  private keys = new Set<string>()
  private yaw = 0
  private pitch = 0
  private pointers = new Map<number, { x: number; y: number }>()
  private distance = 112
  private mode: Mode = 'Chase'
  private selected = -1
  private orbiting = false
  private anchor = new Vector3()
  private hasAnchor = false
  private captureChanged: (state: MouseCapture) => void

  private canvas: HTMLCanvasElement

  constructor(canvas: HTMLCanvasElement, captureChanged: (state: MouseCapture) => void = () => {}) {
    this.canvas = canvas
    this.captureChanged = captureChanged
    this.camera.up.set(0, 0, 1)
    canvas.addEventListener('pointerdown', this.down)
    canvas.addEventListener('pointermove', this.move)
    canvas.addEventListener('lostpointercapture', this.up)
    document.addEventListener('pointerup', this.up)
    canvas.addEventListener('pointercancel', this.up)
    canvas.addEventListener('wheel', this.wheel, { passive: false })
    window.addEventListener('keydown', this.keyDown)
    window.addEventListener('keyup', this.keyUp)
    window.addEventListener('blur', this.clear)
  }

  private keyDown = (e: KeyboardEvent) => {
    if (e.code === 'Escape' && e.target === this.canvas) { this.clear(); this.canvas.blur(); return }
    if (e.target === this.canvas && !e.ctrlKey && !e.altKey) this.keys.add(e.code)
  }
  private keyUp = (e: KeyboardEvent) => this.keys.delete(e.code)
  private clear = () => {
    this.keys.clear()
    for (const id of this.pointers.keys()) {
      if (this.canvas.hasPointerCapture(id)) this.canvas.releasePointerCapture(id)
    }
    this.pointers.clear()
    this.captureChanged('idle')
  }
  private down = (e: PointerEvent) => {
    if (e.button !== 0 || this.mode === 'Eyes') return
    e.preventDefault()
    this.canvas.focus()
    this.canvas.setPointerCapture(e.pointerId)
    this.pointers.set(e.pointerId, { x: e.clientX, y: e.clientY })
    this.captureChanged('dragging')
  }
  private up = (e: PointerEvent) => {
    this.pointers.delete(e.pointerId)
    if (this.canvas.hasPointerCapture(e.pointerId)) this.canvas.releasePointerCapture(e.pointerId)
    if (!this.pointers.size) this.captureChanged('idle')
  }
  private move = (e: PointerEvent) => {
    const previous = this.pointers.get(e.pointerId)
    if (!previous || this.mode === 'Eyes') return
    const other = [...this.pointers].find(([id]) => id !== e.pointerId)?.[1]
    if (other && this.mode === 'Chase') {
      const before = Math.hypot(previous.x - other.x, previous.y - other.y)
      const after = Math.hypot(e.clientX - other.x, e.clientY - other.y)
      if (after > 0) this.distance = MathUtils.clamp(this.distance * before / after, 40, 480)
    } else {
      this.orbiting = true
      this.yaw -= (e.clientX - previous.x) * 0.22
      this.pitch = MathUtils.clamp(this.pitch + (e.clientY - previous.y) * 0.22, -80, 80)
    }
    this.pointers.set(e.pointerId, { x: e.clientX, y: e.clientY })
  }
  private wheel = (e: WheelEvent) => {
    if (this.mode !== 'Chase') return
    e.preventDefault()
    const delta = e.deltaY * (e.deltaMode === 1 ? 16 : e.deltaMode === 2 ? this.canvas.clientHeight : 1)
    this.distance = MathUtils.clamp(this.distance * Math.exp(MathUtils.clamp(delta * 0.001, -1, 1)), 40, 480)
  }

  reset() {
    this.hasAnchor = false
    this.orbiting = false
    this.clear()
    this.yaw = 0
    this.pitch = 0
    this.camera.position.set(0, 0, 128)
  }

  update(mode: Mode, pose: Pose | undefined, seconds: number, selected = -1, impact?: ReturnType<typeof hitImpact>) {
    const { camera } = this
    if (mode !== this.mode || selected !== this.selected) {
      this.distance = 112
      this.orbiting = false
      this.hasAnchor = false
      this.clear()
      this.mode = mode
      this.selected = selected
    }
    const horizontalFov = mode === 'Eyes' ? pose?.fov ?? 90 : 90
    camera.fov = MathUtils.radToDeg(2 * Math.atan(Math.tan(MathUtils.degToRad(horizontalFov) / 2) / (4 / 3)))
    camera.updateProjectionMatrix()
    if (mode !== 'Free') {
      if (pose) {
        const eye = mode === 'Eyes' ? pose.eye : undefined
        if (eye) this.anchor.set(...eye.origin)
        else this.anchor.set(pose.x, pose.y, pose.z + (pose.crouched ? 47 : 64))
        this.hasAnchor = true
        if (mode === 'Eyes' || !this.orbiting) {
          this.yaw = eye?.yaw ?? pose.yaw
          this.pitch = eye?.pitch ?? pose.pitch
        }
      }
      if (!this.hasAnchor) return
      camera.position.copy(this.anchor)
    }
    const yaw = MathUtils.degToRad(this.yaw)
    const pitch = MathUtils.degToRad(MathUtils.clamp(this.pitch, -89, 89))
    const forward = new Vector3(Math.cos(yaw) * Math.cos(pitch), Math.sin(yaw) * Math.cos(pitch), -Math.sin(pitch))
    if (mode === 'Chase') {
      const eye = camera.position.clone()
      camera.position.addScaledVector(forward, -this.distance)
      camera.position.z += 28
      camera.lookAt(eye.addScaledVector(forward, 40))
      return
    }
    if (mode === 'Free') {
      const axis = (pos: string, neg: string) => Number(this.keys.has(pos)) - Number(this.keys.has(neg))
      const speed = seconds * (this.keys.has('ShiftLeft') ? 1100 : 320)
      camera.position.addScaledVector(forward, speed * axis('KeyW', 'KeyS'))
      camera.position.addScaledVector(new Vector3(Math.sin(yaw), -Math.cos(yaw), 0), speed * axis('KeyD', 'KeyA'))
      camera.position.z += speed * axis('KeyE', 'KeyQ')
    }
    camera.lookAt(forward.add(camera.position))
    if (mode === 'Eyes' && pose && impact) {
      camera.rotateX(MathUtils.degToRad(impact.pitch))
      camera.rotateY(MathUtils.degToRad(impact.yaw))
      camera.rotateZ(MathUtils.degToRad(impact.roll))
    }
  }

  dispose() {
    this.canvas.removeEventListener('pointerdown', this.down)
    this.canvas.removeEventListener('pointermove', this.move)
    this.canvas.removeEventListener('lostpointercapture', this.up)
    document.removeEventListener('pointerup', this.up)
    this.canvas.removeEventListener('pointercancel', this.up)
    this.canvas.removeEventListener('wheel', this.wheel)
    window.removeEventListener('keydown', this.keyDown)
    window.removeEventListener('keyup', this.keyUp)
    window.removeEventListener('blur', this.clear)
    this.clear()
  }
}
