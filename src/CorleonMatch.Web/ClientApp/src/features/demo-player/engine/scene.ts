import * as T from 'three'
import type { Surface } from './assets'
import { disposeTree, type PreparedWorld } from './glb'
import { actorClips, createActor } from './animation'
import type { Match, Pose } from './replay'
import type { Mode } from './camera'
import { ReplayEffects } from './effects'
import { PlantedBomb } from './planted-bomb'
import { FirstPerson } from './first-person'

// Render against world depth before drawing the ordinary player materials.
// The rim follows the animated surface without expanding into visible pixels.
function xrayMaterial(color: number) {
  const material = new T.MeshPhongMaterial({
    color: 0x000000, emissive: color, specular: 0x000000,
    transparent: true, opacity: 0.85, depthWrite: false,
    depthFunc: T.GreaterDepth, fog: false,
  })
  material.onBeforeCompile = shader => {
    shader.fragmentShader = shader.fragmentShader.replace(
      '#include <normal_fragment_maps>',
      `#include <normal_fragment_maps>
      float rim = pow(1.0 - abs(dot(normal, normalize(vViewPosition))), 2.0);
      diffuseColor.a *= mix(0.28, 1.0, rim);`,
    )
  }
  return material
}

function marker(color: number) {
  const avatar = new T.Group()
  const material = new T.MeshLambertMaterial({ color })
  // A direction pin makes missing model data explicit.
  const body = new T.Mesh(new T.CylinderGeometry(3, 5, 42, 8), material)
  body.rotation.x = Math.PI / 2
  body.position.z = 21
  const badge = new T.Mesh(new T.OctahedronGeometry(14), material)
  badge.position.z = 51
  const arrow = new T.Mesh(new T.ConeGeometry(6, 14, 8), material)
  arrow.rotation.z = -Math.PI / 2
  arrow.position.set(13, 0, 51)
  avatar.add(body, badge, arrow)
  return avatar
}

// Keep a floor of diffuse skylight in baked interiors. Source stores its atlas
// gamma-encoded. Three decodes the atlas to linear before adding indirect light.
function environment(map: T.Texture | null, light: T.Texture | null, sky: boolean, cutout: number, blend: boolean) {
  if (sky) {
    return new T.MeshBasicMaterial({ map, side: T.DoubleSide, depthWrite: false, fog: false })
  }
  return new T.MeshLambertMaterial({
    side: T.DoubleSide, map, lightMap: light, lightMapIntensity: 3.8,
    alphaTest: cutout, transparent: blend, depthWrite: !blend, vertexColors: blend,
    color: map ? 0xffffff : 0xa2a39b,
    polygonOffset: blend, polygonOffsetFactor: -1,
  })
}

function prepareMap(map: T.Group) {
  map.traverse(node => {
    if (!(node instanceof T.Mesh)) return
    const old = node.material as T.MeshStandardMaterial
    const sky = !!old.userData.sky
    const light = old.userData.sourceLight ? old.aoMap : null
    if (light) {
      light.colorSpace = T.SRGBColorSpace
      light.magFilter = light.minFilter = T.LinearFilter
      light.needsUpdate = true
    }
    if (old.map) old.map.anisotropy = 4
    if (node.geometry.getAttribute('normal') === undefined) node.geometry.computeVertexNormals()
    node.material = environment(old.map, light, sky, old.alphaTest, old.transparent)
    if (sky) node.renderOrder = -10
    old.dispose()
  })
}

function buildLevel(world: PreparedWorld) {
  const textures = new Map<NonNullable<Surface['image']>, T.DataTexture>()
  const level = new T.Group()
  const atlas = world.lightmap
  let light: T.DataTexture | undefined
  if (atlas?.rgb) {
    const rgba = new Uint8Array(atlas.width * atlas.height * 4)
    for (let i = 0, j = 0; i < atlas.data.length; i += 3, j += 4) {
      rgba[j] = atlas.data[i]
      rgba[j + 1] = atlas.data[i + 1]
      rgba[j + 2] = atlas.data[i + 2]
      rgba[j + 3] = 255
    }
    light = new T.DataTexture(rgba, atlas.width, atlas.height)
    light.channel = 1
    light.magFilter = light.minFilter = T.LinearFilter
    light.colorSpace = T.SRGBColorSpace
    light.needsUpdate = true
  }

  function build(parts: Surface[]) {
    const group = new T.Group()
    for (const part of parts) {
      const geo = new T.BufferGeometry()
      geo.setAttribute('position', new T.BufferAttribute(part.pos, 3))
      geo.setAttribute('normal', new T.BufferAttribute(part.nor, 3))
      geo.setAttribute('uv', new T.BufferAttribute(part.uv, 2))
      geo.setIndex(new T.BufferAttribute(part.indices, 1))
      const baked = part.uv2 && !part.sky ? light : undefined
      if (baked && part.uv2) geo.setAttribute('uv1', new T.BufferAttribute(part.uv2, 2))
      if (part.vertexAlpha) {
        const color = new Float32Array(part.vertexAlpha.length * 4).fill(1)
        part.vertexAlpha.forEach((v, i) => { color[i * 4 + 3] = v })
        geo.setAttribute('color', new T.BufferAttribute(color, 4))
      }
      const image = part.image
      let map: T.DataTexture | undefined
      if (image?.rgba) {
        map = textures.get(image)
        if (!map) {
          map = new T.DataTexture(image.rgba, image.width, image.height)
          map.colorSpace = T.SRGBColorSpace
          map.wrapS = map.wrapT = T.RepeatWrapping
          map.magFilter = T.LinearFilter
          map.minFilter = T.LinearMipmapLinearFilter
          map.generateMipmaps = true
          map.anisotropy = 4
          map.needsUpdate = true
          textures.set(image, map)
        }
      }
      const material = environment(map ?? null, baked ?? null, part.sky, part.alphaTest ? 0.42 : 0, !!part.vertexAlpha)
      const mesh = new T.Mesh(geo, material)
      if (part.sky) mesh.renderOrder = -10
      group.add(mesh)
    }
    return group
  }

  if (world.mapScene) {
    prepareMap(world.mapScene)
    level.add(world.mapScene)
  } else level.add(build(world.surfaces))
  const templates = new Map<number, T.Group>()
  for (const [team, color] of [[2, 0xf3a351], [3, 0x56b6ff]]) {
    const parts = world.models.get(team)
    const avatar = world.teams.get(team)?.scene ?? (parts ? build(parts) : marker(color))
    avatar.visible = false
    templates.set(team, avatar)
    level.add(avatar)
  }
  return { level, templates }
}

export class Stage {
  readonly scene = new T.Scene()
  readonly renderer: T.WebGLRenderer
  private actors = new Map<number, ReturnType<typeof createActor>>()
  private gear?: T.Group
  private clips = new Map<number, ReturnType<typeof actorClips>>()
  private templates = new Map<number, T.Group>()
  private level = new T.Group()
  private lastFrame = ''
  private lastView = new T.Matrix4()
  private plantedBomb = new PlantedBomb()
  private firstPerson = new FirstPerson()
  private effects = new ReplayEffects()
  private xray = new Map([
    [2, xrayMaterial(0xff3d48)],
    [3, xrayMaterial(0x349dff)],
  ])

  constructor(canvas: HTMLCanvasElement) {
    this.renderer = new T.WebGLRenderer({ canvas, antialias: true })
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.5))
    this.scene.background = new T.Color(0x8fa9ba)
    const sun = new T.DirectionalLight(0xffecd4, 1.65)
    sun.position.set(-2, -1, 3)
    const sky = new T.HemisphereLight(0xe4f2ff, 0xd7b295, 1.55)
    sky.position.set(0, 0, 1)
    sun.layers.enableAll()
    sky.layers.enableAll()
    this.scene.add(sun, sky, this.effects.world, this.plantedBomb.root)
  }

  setWorld(world: PreparedWorld) {
    this.release()
    const { level, templates } = buildLevel(world)
    this.level = level
    this.gear = world.gear
    this.firstPerson.setPack(world.gear)
    this.plantedBomb.setPack(world.gear)
    if (world.gear) {
      world.gear.visible = false
      level.add(world.gear)
    }
    this.templates = templates
    for (const [team, model] of world.teams) this.clips.set(team, actorClips(model.animations))
    this.scene.add(level)
  }

  draw(camera: T.PerspectiveCamera, poses: Map<number, Pose>, selected: number, mode: Mode, time: number, match: Match) {
    // A paused replay can idle the GPU until camera movement, resizing or seeking.
    const canvas = this.renderer.domElement
    const frame = [time, selected, mode, camera.aspect, canvas.width, canvas.height, camera.fov].join('/')
    camera.updateMatrix()
    if (frame === this.lastFrame && camera.matrix.equals(this.lastView)) return
    this.lastFrame = frame
    this.lastView.copy(camera.matrix)
    for (const actor of this.actors.values()) actor.root.visible = false
    for (const [id, pose] of poses) {
      if (mode === 'Eyes' && id === selected && pose.death === undefined) continue
      let actor = this.actors.get(id)
      if (!actor || actor.team !== pose.team) {
        actor?.remove()
        actor = createActor(this.templates.get(pose.team)!, pose.team, this.clips.get(pose.team) ?? new Map(), this.gear)
        this.level.add(actor.root)
        this.actors.set(id, actor)
      }
      actor.root.visible = true
      actor.root.position.set(pose.x, pose.y, pose.z)
      actor.root.rotation.z = T.MathUtils.degToRad(pose.yaw)
      actor.animate(pose, time)
      // Wardrobe updates can add equipment, so include newly attached meshes.
      actor.root.traverse(node => node.layers.set(pose.team === 3 ? 2 : 1))
    }
    this.plantedBomb.update(match, time)
    this.effects.update(match, time)
    const layers = camera.layers.mask
    const autoClear = this.renderer.autoClear
    const background = this.scene.background
    const override = this.scene.overrideMaterial
    try {
      // Only map geometry writes the depth used by the hidden-player pass.
      camera.layers.set(0)
      this.renderer.render(this.scene, camera)
      this.renderer.autoClear = false
      this.scene.background = null
      for (const [team, material] of this.xray) {
        camera.layers.set(team === 3 ? 2 : 1)
        this.scene.overrideMaterial = material
        this.renderer.render(this.scene, camera)
      }
      // Visible player fragments overwrite any overlapping hidden silhouette.
      this.scene.overrideMaterial = override
      camera.layers.set(1)
      camera.layers.enable(2)
      this.renderer.render(this.scene, camera)
      camera.layers.set(3)
      this.renderer.render(this.scene, camera)
    } finally {
      camera.layers.mask = layers
      this.renderer.autoClear = autoClear
      this.scene.background = background
      this.scene.overrideMaterial = override
    }
    if (mode === 'Eyes') {
      this.firstPerson.draw(this.renderer, camera.aspect, poses.get(selected))
      this.effects.drawOverlay(this.renderer, camera.aspect, match, time, selected, poses.get(selected))
    }
  }

  private release() {
    this.firstPerson.setPack()
    this.plantedBomb.setPack()
    this.lastFrame = ''
    this.level.removeFromParent()
    for (const actor of this.actors.values()) actor.remove()
    disposeTree(this.level)
    this.actors.clear()
    this.clips.clear()
    this.gear = undefined
    this.templates.clear()
  }

  dispose() {
    this.release()
    this.firstPerson.dispose()
    this.effects.dispose()
    for (const material of this.xray.values()) material.dispose()
    this.renderer.dispose()
  }
}
