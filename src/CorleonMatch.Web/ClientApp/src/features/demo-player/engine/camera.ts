import { MathUtils, PerspectiveCamera, Vector3 } from 'three'
import type { Pose } from './replay'

export type Mode = 'Eyes' | 'Chase' | 'Free'
export type MouseCapture = 'idle' | 'captured' | 'unavailable'

export class Spectator {
  readonly camera = new PerspectiveCamera(76, 1, 1, 40000)
  private keys = new Set<string>()
  private yaw = 0
  private pitch = 0
  private dragging = false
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
    document.addEventListener('mousemove', this.lockedMove)
    document.addEventListener('pointerlockchange', this.lockChanged)
    document.addEventListener('pointerlockerror', this.lockError)
    window.addEventListener('keydown', this.keyDown)
    window.addEventListener('keyup', this.keyUp)
    window.addEventListener('blur', this.clear)
  }

  private keyDown = (e: KeyboardEvent) => {
    if (e.code === 'Escape' && (e.target === this.canvas || document.pointerLockElement === this.canvas)) {
      this.clear()
      this.canvas.blur()
      return
    }
    if (e.target === this.canvas && !e.ctrlKey && !e.altKey) this.keys.add(e.code)
  }
  private keyUp = (e: KeyboardEvent) => this.keys.delete(e.code)
  private clear = () => {
    this.keys.clear()
    this.dragging = false
    if (document.pointerLockElement === this.canvas) document.exitPointerLock()
  }
  private down = (e: PointerEvent) => {
    if (e.button !== 0 || this.mode === 'Eyes') return
    this.canvas.focus()
    this.canvas.setPointerCapture(e.pointerId)
    this.dragging = true
    if (this.mode === 'Chase' && e.pointerType === 'mouse') {
      try {
        if (!this.canvas.requestPointerLock) { this.lockError(); return }
        const request = this.canvas.requestPointerLock()
        void request?.catch(this.lockError)
      } catch { this.lockError() }
    }
  }
  private up = () => { this.dragging = false }
  private move = (e: PointerEvent) => {
    if (document.pointerLockElement === this.canvas || !this.dragging || this.mode === 'Eyes') return
    this.rotate(e.movementX, e.movementY)
  }
  private lockedMove = (e: MouseEvent) => {
    if (document.pointerLockElement !== this.canvas || this.mode !== 'Chase') return
    this.rotate(e.movementX, e.movementY)
  }
  private rotate(x: number, y: number) {
    this.orbiting = true
    this.yaw -= x * 0.22
    this.pitch = MathUtils.clamp(this.pitch + y * 0.22, -80, 80)
  }
  private lockChanged = () => {
    const captured = document.pointerLockElement === this.canvas
    this.captureChanged(captured ? 'captured' : 'idle')
    if (!captured) {
      this.dragging = false
      this.keys.clear()
      this.canvas.blur()
    }
  }
  private lockError = () => this.captureChanged('unavailable')

  reset() {
    this.yaw = 0
    this.pitch = 0
    this.camera.position.set(0, 0, 128)
  }

  update(mode: Mode, pose: Pose | undefined, seconds: number, selected = -1) {
    const { camera } = this
    if (mode !== this.mode || selected !== this.selected) {
      this.orbiting = false
      this.hasAnchor = false
      this.clear()
      this.mode = mode
      this.selected = selected
    }
    if (mode !== 'Free') {
      if (pose) {
        this.anchor.set(pose.x, pose.y, pose.z + (pose.crouched ? 47 : 64))
        this.hasAnchor = true
        if (mode === 'Eyes' || !this.orbiting) {
          this.yaw = pose.yaw
          this.pitch = pose.pitch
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
      camera.position.addScaledVector(forward, -112)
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
  }

  dispose() {
    this.canvas.removeEventListener('pointerdown', this.down)
    this.canvas.removeEventListener('pointermove', this.move)
    this.canvas.removeEventListener('lostpointercapture', this.up)
    document.removeEventListener('pointerup', this.up)
    document.removeEventListener('mousemove', this.lockedMove)
    document.removeEventListener('pointerlockchange', this.lockChanged)
    document.removeEventListener('pointerlockerror', this.lockError)
    window.removeEventListener('keydown', this.keyDown)
    window.removeEventListener('keyup', this.keyUp)
    window.removeEventListener('blur', this.clear)
    this.clear()
  }
}
