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
// Load geometry and animation without image decoding or any rendering/browser.
async function load(name) {
 const b=await readFile(resolve(assets,name+'.glb'))
 const length=b.readUInt32LE(12), j=JSON.parse(b.toString('utf8',20,20+length))
 const binary=b.subarray(20+length+8)
 for(const m of j.meshes??[])for(const p of m.primitives)delete p.material
 for(const key of ['images','textures','materials','samplers'])delete j[key]
 j.buffers[0].uri='data:application/octet-stream;base64,'+binary.toString('base64')
 return new GLTFLoader().parseAsync(JSON.stringify(j),'')
}

const gear=await load('gear')
const firearms=gear.scene.children.filter(n=>!n.userData.firstPerson && n.userData.profile && !['gren','knife'].includes(n.userData.profile) && n.userData.asset!=='elite_left')
assert.equal(firearms.length,25)
const states=[{state:'idle',crouched:false},{state:'idle',crouched:true},{state:'walk',crouched:false},{state:'run',crouched:false},{state:'duck_left',crouched:true}]
let cases=0,maxGap=0,maxGeometryDistance=0
const failures=[]
for(const teamId of [2,3]){
 const team=await load(teamId===2?'t':'ct');team.scene.rotation.x=Math.PI/2
 const wrapper=new T.Group();wrapper.add(team.scene)
 const clips=actorClips(team.animations), actor=createActor(wrapper,teamId,clips,gear.scene)
 const pose={x:83,y:-12,z:5,yaw:37,pitch:0,team:teamId,hp:100,armor:100,priorCrouch:false,lastState:'idle',phase:.27,sinceSample:.1}
 for(const source of firearms){
  const item=source.userData.asset
  assert(clips.has('hold_'+source.userData.profile),item+' authored hold')
  for(const [index,state]of states.entries()){
   const current={...pose,...state,item,shot:index===4?{age:.07,item,ordinal:1}:undefined}
   actor.root.position.set(pose.x,pose.y,pose.z);actor.root.rotation.z=T.MathUtils.degToRad(pose.yaw)
   actor.animate(current,10.5);actor.root.updateMatrixWorld(true)
   const gun=actor.root.getObjectByName('css_'+item)
   assert(gun && gun.visible)
   const socketRotation=new T.Quaternion().setFromAxisAngle(new T.Vector3(1,0,0),Math.PI/2)
   assert(gun.quaternion.angleTo(socketRotation)<.00001,item+' geometry converted into Source joint-local frame once')
   for(const side of ['R','L']){
    const hand=actor.root.getObjectByName('ValveBipedBip01_'+side+'_Hand'),goal=actor.root.getObjectByName('ValveBipedweapon_bone_'+side+'Hand')
    const distance=hand.getWorldPosition(new T.Vector3()).distanceTo(goal.getWorldPosition(new T.Vector3()))
    maxGap=Math.max(maxGap,distance)
    if(distance>.05)failures.push({team:teamId,item,state:state.state,crouched:state.crouched,side,distance})
    const lower=hand.parent, upper=lower.parent
    assert(Math.abs(hand.getWorldPosition(new T.Vector3()).distanceTo(lower.getWorldPosition(new T.Vector3()))-hand.position.length())<.0001,'forearm length preserved')
    assert(Math.abs(lower.getWorldPosition(new T.Vector3()).distanceTo(upper.getWorldPosition(new T.Vector3()))-lower.position.length())<.0001,'upper arm length preserved')
   }
   const right=actor.root.getObjectByName('ValveBipedBip01_R_Hand').getWorldPosition(new T.Vector3()),box=new T.Box3()
   gun.traverse(n=>{if(n.isMesh && n.geometry.type!=='OctahedronGeometry'){n.geometry.computeBoundingBox();box.union(n.geometry.boundingBox.clone().applyMatrix4(n.matrixWorld))}})
   const contactDistance=box.distanceToPoint(right)
   maxGeometryDistance=Math.max(maxGeometryDistance,contactDistance)
   assert(contactDistance<2.5,item+' wrist remains beside actual weapon geometry')
   const matrices=()=>{const values=[];actor.root.traverse(n=>{if(n.isBone)values.push(...n.matrixWorld.elements)});return values}
   const before=matrices()
   actor.animate({...pose,state:'run',crouched:true,item:'deagle',shot:{age:.03,item:'deagle',ordinal:0}},30)
   actor.animate(current,10.5);actor.root.updateMatrixWorld(true)
   const after=matrices();assert.equal(after.length,before.length)
   assert(after.every((v,i)=>Math.abs(v-before[i])<.0001),'backwards seek restores authored pose and IK '+teamId+'/'+item+'/'+index)
   cases++
  }
 }
 actor.remove()
}
console.log(JSON.stringify({cases,maxGap,maxGeometryDistance,failures:failures.slice(0,20)}))
assert.equal(failures.length,0,'all authored grip targets reachable')
console.log('World grip checks passed for all 24 firearms plus carried C4, both teams and five movement/fire states.')
