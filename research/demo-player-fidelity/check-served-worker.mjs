// Data-only verification of the actual Vite module graph. No browser, canvas
// or WebGL rendering. Run with node --experimental-vm-modules.
import assert from 'node:assert/strict'
import vm from 'node:vm'
import { readFile } from 'node:fs/promises'
import { fileURLToPath } from 'node:url'

const base = process.env.REPLAY_DEV_URL ?? 'http://localhost:5173'
const demo = process.argv[2] ?? fileURLToPath(new URL('../../artifacts/demo-player-verification/de_dust2.dem', import.meta.url))
const modules = new Map()
async function load(url) {
  if (!modules.has(url)) modules.set(url, (async () => {
    const response = await fetch(url)
    assert(response.ok, `HTTP ${response.status}: ${url}`)
    return new vm.SourceTextModule(await response.text(), {
      identifier: url,
      initializeImportMeta(meta) { meta.url = url },
    })
  })())
  return modules.get(url)
}
async function evaluate(path) {
  const module = await load(new URL(path, base).href)
  if (module.status === 'unlinked') await module.link((specifier, parent) => load(new URL(specifier, parent.identifier).href))
  if (module.status !== 'evaluated') await module.evaluate()
  return module.namespace
}

let match
const previousSelf = globalThis.self
try {
  globalThis.self = { postMessage(message, options) {
    if (message.error) throw new Error(message.error)
    if (message.match) {
      match = message.match
      const transferred = new Set(options?.transfer)
      for (const motion of match.motion) if (motion.eye) {
        assert(Object.values(motion.eye).every(values => transferred.has(values.buffer)), 'worker transfers every first-person eye-track buffer')
      }
    }
  } }
  await evaluate('/src/features/demo-player/engine/demo.worker.ts?type=module&worker_file')
  await self.onmessage({ data: new File([await readFile(demo)], 'capture.dem') })
  assert(match, 'served worker returns a replay')
} finally {
  if (previousSelf === undefined) delete globalThis.self
  else globalThis.self = previousSelf
}

const { hitImpact } = await evaluate('/src/features/demo-player/engine/camera.ts')
const { ReplayEffects } = await evaluate('/src/features/demo-player/engine/effects.ts')
const { sample } = await evaluate('/src/features/demo-player/engine/replay.ts')
const headshot = match.events.find(event => event.type === 'kill' && event.tick === 1742)
assert(headshot?.headshot && match.players[headshot.killer]?.name === 'scorleon')
const firingPose = sample(match, headshot.t).get(headshot.killer)
assert(firingPose?.eye, 'served worker provides the reported headshot firing view')
assert(Math.abs(firingPose.eye.pitch - (-12.9214992064461)) < 0.00001, 'served camera sampling uses the exact firing pitch')
assert.deepEqual(firingPose.eye.origin, [-852.03125, 2325.9375, -19.8125], 'served camera sampling uses the exact firing origin')
const knife = match.motion.flatMap(motion => motion.shots).find(shot => shot.knife === 'slash')
assert(knife, 'served worker decodes recorded primary knife attacks')
assert.equal(sample(match, knife.t + 0.1).get(knife.player)?.shot?.knife, 'slash', 'served sampling exposes the knife animation trigger')
const victim = match.players.findIndex(player => player.name === 'erfan')
assert(victim >= 0, 'reported victim exists')
const effects = new ReplayEffects()
const hits = []
try {
  for (const time of [24.18, 24.42, 24.66]) {
    const hit = match.bloodHits.find(hit => hit.victim === victim && Math.abs(hit.t - time) < 0.01)
    assert(hit, `served worker retains Erfan's nonfatal hit at ${time}`)
    const jolt = hitImpact(match, victim, hit.t + 0.02)
    assert(Math.abs(jolt.pitch) > 1, 'served camera produces the nonfatal hit jolt')
    effects.update({ ...match, events: [], grenades: [], rounds: [], bursts: [], bloodHits: [hit] }, hit.t + 0.1)
    const droplets = effects.world.children.filter(node => node.visible)
    assert.equal(droplets.length, 12, 'served effects produce the nonfatal blood burst')
    hits.push({ time: hit.t, droplets: droplets.length, pitch: jolt.pitch })
  }
} finally { effects.dispose() }
console.log(JSON.stringify({ passed: true, parser: [...modules.keys()].find(url => url.includes('/source1/dist/parser.js')),
  firingView: { tick: headshot.tick, pitch: firingPose.eye.pitch, sampledPitch: firingPose.pitch, origin: firingPose.eye.origin }, hits }))
