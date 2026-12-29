import { readFile, writeFile, mkdir } from 'node:fs/promises'
import { stripTypeScriptTypes } from 'node:module'
import { pathToFileURL, fileURLToPath } from 'node:url'
import { resolve, dirname } from 'node:path'
import assert from 'node:assert/strict'
const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..')
const client = resolve(root, 'src/CorleonMatch.Web/ClientApp')
const { parseDemo } = await import(pathToFileURL(resolve(client, 'node_modules/@gdrjs/core/dist/index.js')))
const temp = resolve(client, '.local/fidelity-check')
await mkdir(temp, { recursive: true })
for (const name of ['replay','auto-spectator','effects','gear','css-engine','playback','camera','planted-bomb']) {
  const source = await readFile(resolve(client, 'src/features/demo-player/engine',name+'.ts'),'utf8')
  await writeFile(resolve(temp,name+'.mjs'),stripTypeScriptTypes(source).replaceAll(/from '\.\/(\w[\w-]*)'/g,"from './$1.mjs'"))
}
const { indexMotion, sample } = await import(pathToFileURL(resolve(temp,'replay.mjs')))
const { createCssReplayEngine } = await import(pathToFileURL(resolve(temp,'css-engine.mjs')))
const { AutoSpectator } = await import(pathToFileURL(resolve(temp,'auto-spectator.mjs')))
const { blindness, smokeWindow, ReplayEffects } = await import(pathToFileURL(resolve(temp,'effects.mjs')))
const { plantedBombAt } = await import(pathToFileURL(resolve(temp,'planted-bomb.mjs')))
const { Playback } = await import(pathToFileURL(resolve(temp,'playback.mjs')))
const duplicateShots=[{type:'shot',player:0,weapon:'elite',t:1,tick:1},{type:'shot',player:0,weapon:'elite',t:1,tick:1},{type:'shot',player:0,weapon:'elite',t:2,tick:2}]
const indexed=indexMotion({count:0,time:new Float32Array(),tick:new Int32Array()},[{}],duplicateShots)
assert.equal(indexed[0].shots.length,2,'duplicate sources produce one visual trigger')
assert.deepEqual(indexed[0].shots.map(s=>s.ordinal),[0,1],'duplicate sources do not skip firing hands')
assert.equal(duplicateShots.length,3,'original gameplay events remain intact')
const alive = { team: 2, hp: 100 }, dead = {...alive, death: 0}
const poses = new Map([[0,alive],[1,{...alive,team:3}],[2,alive]])
const auto = new AutoSpectator()
assert.equal(auto.update(poses,0,10,true,0,0),0)
poses.set(0,dead)
assert.equal(auto.update(poses,0,11,true,0,0),0)
assert.equal(auto.update(poses,0,15.999,true,0,0),0)
assert.equal(auto.update(poses,0,16,true,0,0),2,'living teammate precedes opponent')
assert.equal(auto.update(poses,0,100,true,1,0),0,'seek starts fresh grace period')
assert.equal(auto.update(poses,0,104.9,true,1,0),0)
assert.equal(auto.update(poses,0,105,true,1,1),0,'manual same-player selection resets')
poses.set(0,alive); auto.update(poses,0,106,true,1,1); poses.set(0,dead)
assert.equal(auto.update(poses,0,110,true,1,1),0,'respawn cancels previous countdown')
assert.equal(auto.update(poses,0,115,false,1,1),0,'toggle suppresses switches')
assert.equal(auto.update(new Map([[0,dead]]),0,1000,true,2,1),0,'no living player retains selection')
assert.equal(auto.update(poses,-1,1000,true,2,1),-1,'free camera remains selected')
const synthetic={ events:[{type:'blind',player:0,t:10,duration:5,alpha:255},{type:'blind',player:0,t:12,duration:1,alpha:128}],rounds:[] }
assert.equal(blindness(synthetic,0,9),0)
assert.equal(blindness(synthetic,1,10),0)
assert.equal(blindness(synthetic,0,10),1)
const fading=blindness(synthetic,0,12.5)
assert(fading>0 && fading<1)
assert.equal(blindness(synthetic,0,15),0)
assert.equal(blindness(synthetic,0,10),1,'seek restores flash')
synthetic.rounds=[{start:12}];assert(blindness(synthetic,0,12.5)<.51,'new round excludes previous blindness')
const overlay = new ReplayEffects()
function overlayAt(pose, match = { events: [], rounds: [] }) {
  let uniforms
  const renderer = { autoClear: true, domElement: { clientHeight: 480 }, render(scene) {
    uniforms = Object.fromEntries(Object.entries(scene.children[0].material.uniforms).map(([key, uniform]) => [key, uniform.value]))
  }}
  overlay.drawOverlay(renderer, 16 / 9, match, 10, 0, pose)
  assert.equal(renderer.autoClear, true)
  return uniforms
}
for (const item of ['weapon_ak47', 'deagle', 'knife', 'flashbang', 'c4']) {
  assert.equal(overlayAt({ item }).reticle, 1)
}
for (const item of ['awp', 'weapon_scout', 'g3sg1', 'sg550']) {
  assert.equal(overlayAt({ item, fov: 90 }), undefined)
  const scoped = overlayAt({ item, fov: 40 })
  assert.equal(scoped.scope, 1)
  assert.equal(scoped.reticle, 0)
}
assert.equal(overlayAt({ item: 'ak47', death: 0 }), undefined)
assert.equal(overlayAt({ item: '' }), undefined)
assert.equal(overlayAt(undefined), undefined)
assert.equal(overlayAt({ item: 'ak47' }, { events: [{ type: 'blind', t: 10, player: 0, duration: 1 }], rounds: [] }).flash, 1)
overlay.dispose()
let deaths=0, grenades=0, flashes=0, scopes=0, bombs=0
for (const map of ['de_dust2','de_mirage']) {
  const views=[], bombPositions=[], bursts=[], bloodHits=[]
  const m=parseDemo(await readFile(resolve(root,'artifacts/demo-player-verification',map+'.dem')),[createCssReplayEngine(views,bombPositions,bursts,bloodHits)],{sampleRate:16})
  const match={...m, views, bombs:bombPositions, bursts, bloodHits, motion:indexMotion(m.frames,m.tracks,m.events)}
  assert.equal(m.events.filter(e=>e.type==='shot').length,map==='de_dust2'?1310:1506,'visual extraction preserves firing events')
  grenades+=m.grenades.length; flashes+=m.events.filter(e=>e.type==='blind').length; scopes+=views.flat().filter(v=>v.fov<60).length; bombs+=bombPositions.length
  const player=new Playback(match);player.playing=true;player.setSpeed(2);const revision=player.revision;player.advance(.5);assert.equal(player.time,1);assert.equal(player.revision,revision);player.seek(5);assert.equal(player.revision,revision+1)
  for(const death of m.events.filter(e=>e.type==='kill')) {
    const follow=new AutoSpectator();const before=sample(match,death.t-.1)
    if(!before.has(death.victim))continue
    follow.update(before,death.victim,death.t-.1,true,0,0)
    assert.equal(follow.update(sample(match,death.t+.1),death.victim,death.t+.1,true,0,0),death.victim)
    assert.equal(follow.update(sample(match,death.t+4.9),death.victim,death.t+4.9,true,0,0),death.victim)
    deaths++
  }
  for(const event of m.events.filter(e=>e.type==='bomb' && e.action==='defused')) {
    assert(plantedBombAt(match,event.t-.1),'planted C4 visible before defuse')
    assert.equal(plantedBombAt(match,event.t+.1),undefined,'defused C4 hidden')
    assert(plantedBombAt(match,event.t-.1),'backwards seek restores planted C4')
  }
  if(map==='de_mirage') {
    assert(plantedBombAt(match,757),'reported 12:37 moment shows C4')
    assert.equal(plantedBombAt(match,758.5),undefined,'C4 disappears at recorded detonation')
    assert(plantedBombAt(match,757),'seeking back from detonation restores C4')
    assert.equal(plantedBombAt(match,0),undefined,'no bomb before planting')
  }
  const effects=new ReplayEffects()
  assert.equal(m.events.filter(e => e.type === 'hurt').length, 0, 'these SourceTV fixtures omit damage events')
  assert.equal(bloodHits.length, m.events.filter(e => e.type === 'kill' && e.headshot && e.pos).length,
    'confirmed headshot deaths produce blood when damage events are absent')
  const hit = bloodHits[0]
  const bloodOnly = { ...match, events: [], grenades: [], rounds: [], bursts: [], bloodHits: [hit] }
  const shown = () => effects.world.children.filter(node => node.visible).map(node => node.position.toArray())
  effects.update(bloodOnly, hit.t + 0.1)
  const drops = shown()
  assert.equal(drops.length, 7)
  effects.update(bloodOnly, hit.t + 0.3)
  assert.equal(shown().length, 0)
  effects.update(bloodOnly, hit.t - 0.1)
  assert.equal(shown().length, 0)
  effects.update(bloodOnly, hit.t + 0.1)
  assert.deepEqual(shown(), drops, 'seeking restores blood particles at the recorded position')
  for(const g of m.grenades) {
    if(g.kind==='smoke') { const window=smokeWindow(g);assert(window.end>window.start);const t=window.start+2;effects.update(match,t);const first=effects.world.children.filter(n=>n.visible).map(n=>n.position.toArray());effects.update(match,0);effects.update(match,t);assert.deepEqual(effects.world.children.filter(n=>n.visible).map(n=>n.position.toArray()),first,'smoke reconstructs after backwards seek') }
    if(g.thrower!==undefined && g.t0>=0.18) {
      const p=sample(match,g.t0-.05).get(g.thrower)
      if(p && p.death===undefined)assert(p.throwing,'recorded projectile gives throw gesture')
    }
  }
  for(const e of m.events.filter(e=>e.type==='blind')) {
    const peak=blindness(match,e.player,e.t+.001);assert(peak>0);assert.equal(blindness(match,e.player,e.t+e.duration+1),0)
  }
  for(const burst of bursts.filter(b=>b.kind==='explosion')) {
    effects.update({...match, events:[], grenades:[], rounds:[], bursts:[burst], bloodHits:[]},burst.t+.01)
    assert(effects.world.children.some(n=>n.visible),'recorded explosion renders')
    effects.update({...match, events:[], grenades:[], rounds:[], bursts:[burst], bloodHits:[]},burst.t+2)
    assert(!effects.world.children.some(n=>n.visible),'expired particles disappear')
  }
  effects.dispose()
  console.log(JSON.stringify({map,grenades:m.grenades.length,blind:m.events.filter(e=>e.type==='blind').length,scopedChanges:views.flat().filter(v=>v.fov<60).length,bombPositions:bombPositions.length,bursts:bursts.length,bloodHits:bloodHits.length}))
}
assert.equal(grenades,64); assert.equal(flashes,26);assert(scopes>0);assert(bombs>0)
console.log(JSON.stringify({passed:true,deaths,grenades,flashes,scopes,bombs,checks:['grace period','same-team priority','seek/manual reset','respawn','disabled/free/no-target','pause/speed revisions','overlapping blindness','smoke seek reconstruction','recorded throw gesture','FOV extraction','C4 positions']}))
const { Spectator } = await import(pathToFileURL(resolve(temp,'camera.mjs')))
globalThis.document = new EventTarget()
globalThis.window = new EventTarget()
class Canvas extends EventTarget {
  clientHeight = 600
  captured = new Set()
  focus() {}
  blur() {}
  setPointerCapture(id) {this.captured.add(id)}
  hasPointerCapture(id) {return this.captured.has(id)}
  releasePointerCapture(id) {this.captured.delete(id)}
  requestPointerLock() {throw Error('Pointer Lock must never be used')}
}
const canvas=new Canvas(), camera=new Spectator(canvas)
const pose={x:100,y:100,z:0,yaw:30,pitch:10,crouched:false,fov:15}
camera.update('Eyes',pose,0,0)
assert(camera.camera.fov<20,'recorded sniper FOV')
camera.update('Chase',pose,0,0)
assert(camera.camera.fov>60,'third person restores ordinary FOV')
function pointer(type,id,x,y) {const e=new Event(type,{cancelable:true});Object.assign(e,{pointerId:id,clientX:x,clientY:y,button:0});canvas.dispatchEvent(e);if(type==='pointerup')document.dispatchEvent(e)}
const start=camera.camera.position.clone()
pointer('pointerdown',1,100,100);pointer('pointermove',1,160,130);camera.update('Chase',pose,0,0)
assert(start.distanceTo(camera.camera.position)>1,'drag orbits')
pointer('pointerup',1,160,130);const stopped=camera.camera.position.clone();pointer('pointermove',1,200,170);camera.update('Chase',pose,0,0)
assert.deepEqual(camera.camera.position.toArray(),stopped.toArray(),'release ends rotation')
const wheel=new Event('wheel',{cancelable:true});Object.assign(wheel,{deltaY:-100,deltaMode:0});canvas.dispatchEvent(wheel);camera.update('Chase',pose,0,0)
assert(stopped.distanceTo(camera.camera.position)>1,'wheel zooms')
pointer('pointerdown',1,100,100);pointer('pointerdown',2,200,100);const beforePinch=camera.camera.position.clone();pointer('pointermove',2,260,100);camera.update('Chase',pose,0,0)
assert(beforePinch.distanceTo(camera.camera.position)>1,'pinch zooms')
pointer('pointercancel',1,100,100);pointer('lostpointercapture',2,260,100);const cancelled=camera.camera.position.clone();pointer('pointermove',2,400,200);camera.update('Chase',pose,0,0)
assert.deepEqual(camera.camera.position.toArray(),cancelled.toArray(),'cancel/lost capture stop gestures')
camera.dispose()
console.log(JSON.stringify({cameraChecks:true,checks:['recorded zoom','third-person FOV reset','drag orbit','release','wheel','pinch','pointer cancellation','no Pointer Lock']}))
