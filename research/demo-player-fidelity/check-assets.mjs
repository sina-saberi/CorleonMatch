import { readFile,writeFile,mkdir } from 'node:fs/promises'
import { stripTypeScriptTypes } from 'node:module'
import { resolve,dirname } from 'node:path'
import { fileURLToPath,pathToFileURL } from 'node:url'
import assert from 'node:assert/strict'
globalThis.ProgressEvent ??= class extends Event { constructor(type, data) { super(type);Object.assign(this,data) } }
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..')
const client=resolve(root,'src/CorleonMatch.Web/ClientApp'), temp=resolve(client,'.local/fidelity-check')
const assets=process.env.REPLAY_ASSETS ?? resolve(client,'.local/replay-assets')
await mkdir(temp,{recursive:true})
for(const name of ['gear','animation','first-person','planted-bomb','arm-ik']) {
 const code=await readFile(resolve(client,'src/features/demo-player/engine',name+'.ts'),'utf8')
 await writeFile(resolve(temp,name+'.mjs'),stripTypeScriptTypes(code).replaceAll(/from '\.\/(\w[\w-]*)'/g,"from './$1.mjs'"))
}
const T=await import(pathToFileURL(resolve(client,'node_modules/three/build/three.module.js')))
const {GLTFLoader}=await import(pathToFileURL(resolve(client,'node_modules/three/examples/jsm/loaders/GLTFLoader.js')))
const {actorClips,createActor}=await import(pathToFileURL(resolve(temp,'animation.mjs')))
const {FirstPerson}=await import(pathToFileURL(resolve(temp,'first-person.mjs')))
// Load geometry and animation without image decoding or any rendering/browser.
async function load(name) {
 const b=await readFile(resolve(assets,name+'.glb'))
 const length=b.readUInt32LE(12), j=JSON.parse(b.toString('utf8',20,20+length))
 const binary=b.subarray(20+length+8)
 for(const m of j.meshes??[])for(const p of m.primitives)delete p.material
 for(const key of ['images','textures','materials','samplers'])delete j[key]
 j.buffers[0].uri='data:application/octet-stream;base64,'+binary.toString('base64')
 const gltf=await new GLTFLoader().parseAsync(JSON.stringify(j),'')
 gltf.scene.animations=gltf.animations
 return gltf
}
const {PlantedBomb}=await import(pathToFileURL(resolve(temp,'planted-bomb.mjs')))
const gear=await load('gear'), team=await load('t')
const planted=new PlantedBomb();planted.setPack(gear.scene)
assert(planted.root.children.length>0,'dedicated planted C4 art available')
const plantedBounds=new T.Box3().setFromObject(planted.root.children[0])
assert(plantedBounds.getSize(new T.Vector3()).length()>1,'planted C4 has geometry')
console.log('Planted C4 bounds',plantedBounds.min.toArray(),plantedBounds.max.toArray())
planted.setPack()
assert.equal(planted.root.children.length,0,'map cleanup releases planted model reference')
for(const name of ['css_elite','css_elite_left','css_view_elite']) {
 const node=gear.scene.getObjectByName(name);assert(node,name)
 const meshes=[];node.traverse(n=>{if(n.isMesh){assert(n.geometry.attributes.position.count>0,name+' has geometry');meshes.push(n)}})
 assert(meshes.length>0)
 if(name==='css_view_elite'){assert(node.children.some(n=>n.userData.viewHand==='l'));assert(node.children.some(n=>n.userData.viewHand==='r'))}
}
const clips=actorClips(team.animations)
assert(clips.has('throw'));assert(clips.has('throw_low'));assert(clips.has('hold_m4_crouch'))
for(const hand of ['l','r'])assert(clips.get('fire_elite_'+hand).tracks.every(t=>hand==='l'?/_L_/i.test(t.name):/_R_|weapon_bone/i.test(t.name)))
team.scene.rotation.x=Math.PI/2
const wrapper=new T.Group();wrapper.add(team.scene)
const actor=createActor(wrapper,2,clips,gear.scene)
const pose={x:0,y:0,z:0,yaw:0,pitch:0,team:2,hp:100,armor:100,crouched:false,priorCrouch:false,state:'idle',lastState:'idle',phase:0,sinceSample:0,item:'elite',shot:{age:.02,item:'elite',ordinal:0}}
actor.animate(pose,10);actor.root.updateMatrixWorld(true)
assert.equal(actor.root.getObjectByName('css_elite').parent.name,'ValveBipedweapon_bone')
assert.equal(actor.root.getObjectByName('css_elite_left').parent.name,'ValveBipedBip01_L_Hand')
for(const ordinal of [0,1,0]) {
 actor.animate({...pose,shot:{...pose.shot,ordinal}},10);actor.root.updateMatrixWorld(true)
 const flashes=[];actor.root.traverse(n=>{if(n.isMesh&&n.geometry.type==='OctahedronGeometry'&&n.visible)flashes.push(n)})
 assert.equal(flashes.length,1,'one flash per recorded shot')
 assert.equal(flashes[0].parent.userData.hand,ordinal%2?'l':'r')
}
const first=new FirstPerson();first.setPack(gear.scene)
let scene
const renderer={autoClear:true,clearDepth(){},render(s){scene=s}}
const origins=[]
for(const item of gear.scene.children.filter(n=>n.userData.firstPerson && !['c4','flashbang','smokegrenade','hegrenade','knife_t'].includes(n.userData.asset)).map(n=>n.userData.asset)) {
 first.draw(renderer,16/9,{...pose,item,shot:{age:.02,item,ordinal:0}})
 const flash=scene.children.find(n=>n.geometry?.type==='OctahedronGeometry')
 const line=scene.children.find(n=>n.isLine)
 assert(flash.visible,item+' flash')
 const equipped=scene.getObjectByName('css_view_'+item)
 const bounds=new T.Box3().setFromObject(equipped)
 assert(bounds.distanceToPoint(flash.position)<8,item+' authored muzzle remains near weapon geometry')
 const a=line.geometry.attributes.position
 const direction=new T.Vector3(a.getX(1)-a.getX(0),a.getY(1)-a.getY(0),a.getZ(1)-a.getZ(0)).normalize()
 origins.push({item,pos:flash.position.toArray().map(n=>Number(n.toFixed(2))),direction:direction.toArray().map(n=>Number(n.toFixed(2)))})
 assert(direction.z<-.6,item+' muzzle points forward')
}
first.draw(renderer,16/9,pose)
const left=scene.getObjectByName('view_muzzle_elite_2'), right=scene.getObjectByName('view_muzzle_elite_1')
const flash=scene.children.find(n=>n.geometry?.type==='OctahedronGeometry')
assert(flash.position.distanceTo(right.getWorldPosition(new T.Vector3()))<.001)
first.draw(renderer,16/9,{...pose,shot:{...pose.shot,ordinal:1}})
assert(flash.position.distanceTo(left.getWorldPosition(new T.Vector3()))<.001)
const leftMesh=scene.getObjectByName('css_view_elite').children.find(n=>n.userData.viewHand==='l')
const leftMoved=leftMesh.position.clone()
first.draw(renderer,16/9,{...pose,shot:undefined})
assert(leftMoved.distanceTo(leftMesh.position)>0,'only active hand recoils')
assert(gear.scene.getObjectByName('css_view_knife_t')?.userData.animatedKnife, 'knife view retains its original armature')
for(const name of ['knife_idle','knife_slash_1','knife_slash_2','knife_stab'])assert(gear.animations.some(clip=>clip.name===name),'authored '+name+' animation exists')
const knifePose={...pose,item:'knife',shot:undefined}
function knifeFrame(kind,age=0.18,ordinal=0){
 first.draw(renderer,16/9,{...knifePose,shot:kind?{item:'knife',age,ordinal,knife:kind}:undefined})
 const result=[]
 scene.getObjectByName('css_view_knife_t').traverse(node=>{if(node.isBone)result.push(...node.position.toArray(),...node.quaternion.toArray())})
 assert(!scene.children.find(n=>n.geometry?.type==='OctahedronGeometry').visible,'knife attacks never produce a muzzle flash')
 return result
}
const knifeIdle=knifeFrame(),slash=knifeFrame('slash'),otherSlash=knifeFrame('slash',0.18,1),stab=knifeFrame('stab')
assert(knifeIdle.length>0,'original view-model bones are retained')
assert.notDeepEqual(slash,knifeIdle,'slash moves the knife and original hands')
assert.notDeepEqual(otherSlash,slash,'consecutive slashes use distinct authored swings')
assert.notDeepEqual(stab,slash,'stab has a distinct authored thrust')
knifeFrame('stab',0.5)
assert.deepEqual(knifeFrame('slash'),slash,'backwards seeking restores exact knife pose')
assert.deepEqual(knifeFrame(),knifeIdle,'attack completion restores the idle pose')
function worldKnife(kind){
 actor.animate({...knifePose,shot:kind?{item:'knife',age:0.18,ordinal:0,knife:kind}:undefined},20)
 actor.root.updateMatrixWorld(true)
 return actor.root.getObjectByName('ValveBipedBip01_R_Hand').getWorldPosition(new T.Vector3()).toArray()
}
const worldIdle=worldKnife(),worldSlash=worldKnife('slash'),worldStab=worldKnife('stab')
assert.notDeepEqual(worldSlash,worldIdle,'third-person slash moves the knife hand')
assert.notDeepEqual(worldStab,worldIdle,'third-person stab moves the knife hand')
assert.notDeepEqual(worldStab,worldSlash,'third-person slash and thrust differ')
assert.deepEqual(worldKnife('slash'),worldSlash,'third-person slash is seek-stable')
assert.deepEqual(worldKnife(),worldIdle,'third-person knife motion leaves no accumulated offset')
actor.animate(pose,20);actor.root.updateMatrixWorld(true)
assert(actor.root.getObjectByName('ValveBipedBip01_R_Hand').getWorldPosition(new T.Vector3()).distanceTo(
 actor.root.getObjectByName('ValveBipedweapon_bone_RHand').getWorldPosition(new T.Vector3()))<0.01,'switching back to a firearm restores hand IK')
first.draw(renderer,16/9,pose)
assert(scene.children.find(n=>n.geometry?.type==='OctahedronGeometry').visible,'switching back to a firearm restores muzzle effects')
first.dispose();actor.remove()
console.log(JSON.stringify({passed:true,clips:clips.size,origins,checks:['nonempty dual pistol/hand meshes','authored throw and grip clips','correct left/right sockets','one muzzle per shot','seek-stable hand choice','first-person muzzle direction','independent visual recoil','authored knife slash/stab','third-person knife motion','knife seeking and idle recovery','knife-to-firearm switching']}))
