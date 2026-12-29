import * as T from 'three'
import { grenadeAt } from '@gdrjs/core'
import { isScoped, isSniper } from './gear'
import type { Match, Pose } from './replay'

export function blindness(match: Match, player: number, time: number) {
  let alpha = 0
  const round = match.rounds.findLast(r => r.start <= time)?.start ?? 0
  for (const e of match.events) {
    if (e.t > time) break
    if (e.type !== 'blind' || e.player !== player || e.t < round || e.duration <= 0) continue
    const age = time - e.t
    if (age >= e.duration) continue
    const peak = T.MathUtils.clamp((e.alpha ?? 255) / 255, 0, 1)
    const hold = Math.min(e.duration * 0.2, 1)
    alpha = Math.max(alpha, peak * (1 - T.MathUtils.smoothstep(age, hold, e.duration)))
  }
  return alpha
}

export function smokeWindow(g: Match['grenades'][number]) {
  // Prefer decoded cloud lifetime. The bounded fallback is cosmetic only.
  const start = g.effectStart ?? g.t1
  return { start, end: g.effectEnd ?? start + 18 }
}

// Rebuild a bounded pool from absolute demo time; never accumulate particles
// with animation-frame deltas, so pausing and reverse seeking are deterministic.
export class ReplayEffects {
  readonly world = new T.Group()
  private pools: T.Mesh[][] = []
  private overlayScene = new T.Scene()
  private overlayCamera = new T.Camera()
  private overlay = new T.ShaderMaterial({
    transparent: true, depthTest: false, depthWrite: false,
    uniforms: {
      flash: { value: 0 }, scope: { value: 0 }, reticle: { value: 0 },
      aspect: { value: 1 }, height: { value: 1 },
    },
    vertexShader: 'varying vec2 uv0; void main(){ uv0=uv; gl_Position=vec4(position.xy,0.,1.); }',
    fragmentShader: `
      varying vec2 uv0;
      uniform float flash, scope, reticle, aspect, height;
      void main() {
        vec2 p = (uv0 - .5) * vec2(aspect, 1.);
        float radius = length(p);
        float axis = min(abs(p.x), abs(p.y));
        float scopeMask = scope * step(.48, radius);
        float scopeLines = scope * (1. - step(.0008, axis)) * step(.018, radius);
        float along = max(abs(p.x), abs(p.y)) * height;
        float across = axis * height;
        float outline = reticle * step(3., along) * (1. - step(10., along)) * (1. - step(2., across));
        float line = reticle * step(4., along) * (1. - step(9., along)) * (1. - step(1., across));
        float alpha = flash + max(max(scopeMask, scopeLines), outline) * (1. - flash);
        float white = flash + line * (1. - flash);
        gl_FragColor = vec4(vec3(alpha > 0. ? white / alpha : 0.), alpha);
      }`,
  })
  private quad = new T.Mesh(new T.PlaneGeometry(2, 2), this.overlay)
  private sphere = new T.SphereGeometry(1, 10, 7)
  private projectileGeometry = new T.SphereGeometry(2.4, 8, 6)
  private projectileMaterial = new T.MeshLambertMaterial({ color: 0x526044 })
  private projectiles: T.Object3D[] = []
  private bloodGeometry = new T.OctahedronGeometry(1)
  private droplets: T.Mesh<T.OctahedronGeometry, T.MeshBasicMaterial>[] = []

  constructor() {
    this.world.layers.set(3)
    this.overlayScene.add(this.quad)
  }

  update(match: Match, time: number) {
    let used = 0, flying = 0
    const roundStart = match.rounds.findLast(r => r.start <= time)?.start ?? 0
    const effect = (pos: ArrayLike<number>, age: number, life: number, radius: number, smoke: boolean, seed: number, white = false) => {
      if (age < 0 || age >= life) return
      let meshes = this.pools[used++]
      if (!meshes) {
        meshes = Array.from({ length: 12 }, () => {
          const material = new T.MeshBasicMaterial({ transparent: true, depthWrite: false, side: T.DoubleSide })
          const mesh = new T.Mesh(this.sphere, material)
          mesh.layers.set(3)
          this.world.add(mesh)
          return mesh
        })
        this.pools.push(meshes)
      }
      const growth = smoke ? T.MathUtils.smoothstep(age, 0, 1.5) : Math.min(1, age / 0.2)
      const fade = smoke ? 1 - T.MathUtils.smoothstep(age, Math.max(1.5, life - 4), life) : 1 - age / life
      for (let i = 0; i < meshes.length; i++) {
        const mesh = meshes[i], a = i * 2.39996 + seed
        mesh.visible = true
        const spread = smoke ? radius * 0.5 * growth : radius * age / life
        mesh.position.set(pos[0] + Math.cos(a) * spread, pos[1] + Math.sin(a) * spread,
          pos[2] + (smoke ? 20 + (i % 3) * 22 : 8 + (i % 4) * spread * 0.25))
        mesh.scale.setScalar(smoke ? (42 + i % 3 * 8) * growth : 4 + 16 * fade)
        const mat = mesh.material as T.MeshBasicMaterial
        mat.color.setHex(smoke ? 0xadb1ae : white ? 0xffffff : 0xffc073)
        mat.opacity = (smoke ? 0.28 : 0.7) * fade * (smoke ? growth : 1)
      }
    }
    for (const [index, g] of match.grenades.entries()) {
      if (g.t0 < roundStart || !g.path.length || time < g.t0) continue
      if (time < g.t1) {
        const p = grenadeAt(g, time)
        if (p) {
          let mesh = this.projectiles[flying]
          if (!mesh) {
            // Correct held models are optional; projectile art remains lightweight.
            mesh = new T.Mesh(this.projectileGeometry, this.projectileMaterial)
            mesh.layers.set(3)
            this.world.add(mesh)
            this.projectiles.push(mesh)
          }
          flying++
          mesh.visible = true
          mesh.position.set(p[0], p[1], p[2])
        }
      }
      const pos = g.path.subarray(g.path.length - 3)
      if (g.kind === 'smoke') {
        const { start, end } = smokeWindow(g)
        effect(pos, time - start, end - start, 125, true, index)
      }
    }
    for (const burst of match.bursts) {
      if (burst.t < roundStart || burst.t > time) continue
      const flash = burst.kind === 'light'
      // A white dynamic light counts as a flash detonation only when a
      // recorded flash projectile ends beside it at the same replay instant.
      if (flash && !match.grenades.some(g => g.kind === 'flash' && Math.abs(g.tEnd - burst.t) < 0.3
        && Math.hypot(g.path[g.path.length - 3] - burst.pos[0], g.path[g.path.length - 2] - burst.pos[1],
          g.path[g.path.length - 1] - burst.pos[2]) < 96)) continue
      effect(burst.pos, time - burst.t, flash ? 0.18 : 0.7,
        flash ? 30 : T.MathUtils.clamp(burst.radius * 0.2, 45, 280), false, burst.t, flash)
    }
    for (const e of match.events) {
      if (e.t < roundStart || e.t > time) continue
      const c4 = e.type === 'bomb' && e.action === 'exploded'
      const roundExplosion = e.type === 'round_end' && e.reason === 'bomb_exploded'
        && !match.events.some(other => other.type === 'bomb' && other.action === 'exploded' && Math.abs(other.t - e.t) < 0.3)
      if (c4 || roundExplosion) {
        const recorded = match.bombs.findLast(b => b.t >= roundStart && b.t <= e.t)
        const pos = recorded?.pos ?? (e.type === 'bomb' ? e.pos : undefined)
        if (pos && !match.bursts.some(b => b.kind === 'explosion' && Math.abs(b.t - e.t) < 0.3
          && Math.hypot(b.pos[0] - pos[0], b.pos[1] - pos[1], b.pos[2] - pos[2]) < 96)) effect(pos, time - e.t, 1.2, 280, false, e.tick)
      }
      if (e.type === 'grenade') {
        const duplicate = e.kind === 'smoke' ? match.grenades.some(g => g.kind === e.kind && Math.abs((g.effectStart ?? g.t1) - e.t) < 0.3)
          : match.bursts.some(b => b.kind === (e.kind === 'flash' ? 'light' : 'explosion') && Math.abs(b.t - e.t) < 0.3
            && Math.hypot(b.pos[0] - e.pos[0], b.pos[1] - e.pos[1], b.pos[2] - e.pos[2]) < 96)
        if (!duplicate) effect(e.pos, time - e.t, e.kind === 'smoke' ? 18 : e.kind === 'flash' ? 0.18 : 0.7,
          e.kind === 'smoke' ? 125 : 100, e.kind === 'smoke', e.tick, e.kind === 'flash')
      }
    }
    for (let i = used; i < this.pools.length; i++) for (const mesh of this.pools[i]) mesh.visible = false
    for (let i = flying; i < this.projectiles.length; i++) this.projectiles[i].visible = false
    this.updateBlood(match.bloodHits, time, roundStart)
  }

  private updateBlood(hits: Match['bloodHits'], time: number, roundStart: number) {
    const lifetime = 0.6
    let used = 0
    for (let index = hits.length - 1; index >= 0 && used < 384; index--) {
      const { t, pos } = hits[index]
      const age = time - t
      if (age < 0) continue
      if (age >= lifetime || t < roundStart) break
      for (let i = 0; i < 12; i++) {
        let drop = this.droplets[used++]
        if (!drop) {
          drop = new T.Mesh(this.bloodGeometry, new T.MeshBasicMaterial({
            color: 0xbd202a, transparent: true, depthWrite: false,
          }))
          drop.layers.set(3)
          this.world.add(drop)
          this.droplets.push(drop)
        }
        const angle = 2.4 * i + t * 7
        // Start outside the impact point so the victim's surface does not
        // conceal the entire burst during its first frames.
        const spread = 5 + age * (25 + (i % 3) * 16)
        drop.position.set(pos[0] + Math.cos(angle) * spread, pos[1] + Math.sin(angle) * spread,
          pos[2] + age * (14 + (i % 4) * 9) - 70 * age * age)
        drop.scale.setScalar((2.2 + (i % 3) * 0.65) * (1 - 0.35 * age / lifetime))
        drop.material.opacity = 0.95 * (1 - T.MathUtils.smoothstep(age, 0.12, lifetime))
        drop.visible = true
      }
    }
    for (let i = used; i < this.droplets.length; i++) this.droplets[i].visible = false
  }

  drawOverlay(renderer: T.WebGLRenderer, aspect: number, match: Match, time: number, selected: number, pose?: Pose) {
    const live = pose && pose.death === undefined ? pose : undefined
    const item = live?.item || live?.shot?.item
    const { flash, scope, reticle, aspect: ratio, height } = this.overlay.uniforms
    flash.value = live ? blindness(match, selected, time) : 0
    scope.value = live && isScoped(live) ? 1 : 0
    reticle.value = item?.trim() && !isSniper(item) ? 1 : 0
    if (!flash.value && !scope.value && !reticle.value) return
    ratio.value = aspect
    height.value = renderer.domElement.clientHeight
    const clear = renderer.autoClear
    try { renderer.autoClear = false; renderer.render(this.overlayScene, this.overlayCamera) }
    finally { renderer.autoClear = clear }
  }

  dispose() {
    for (const pool of this.pools) for (const mesh of pool) (mesh.material as T.Material).dispose()
    this.sphere.dispose()
    this.projectileGeometry.dispose()
    this.projectileMaterial.dispose()
    this.bloodGeometry.dispose()
    for (const drop of this.droplets) drop.material.dispose()
    this.quad.geometry.dispose()
    this.overlay.dispose()
    this.world.clear()
  }
}
