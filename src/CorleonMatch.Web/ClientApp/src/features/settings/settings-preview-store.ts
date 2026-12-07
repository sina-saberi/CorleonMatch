import { create } from 'zustand'

export const permissionGroups=[
 {key:'tournaments',permissions:['viewTournaments','createTournaments','editTournaments','startTournaments','abortTournaments']},
 {key:'players',permissions:['viewPlayers','createPlayers','editPlayers','deletePlayers']},
 {key:'reports',permissions:['viewReports']},
 {key:'administration',permissions:['manageRoles','manageTelegram','viewLogs']}
] as const
export type Permission=typeof permissionGroups[number]['permissions'][number]
export const permissions=permissionGroups.flatMap(g=>[...g.permissions])
export type Role={id:string;name:string;description:string;system:boolean;permissions:Permission[]}
export type AuditAction='created'|'updated'|'deleted'|'configured'
export type AuditResource='roleResource'|'telegramResource'|'playerResource'|'tournamentResource'
export type AuditEntry={id:string;date:string;actor:string;action:AuditAction;resource:AuditResource;target:string;before:string;after:string}
export type TelegramConfig={chatId:string;topicId:string;proxyEnabled:boolean;proxyUrl:string;announce:boolean;polls:boolean;results:boolean;highlights:boolean;announcementTemplate:string;pollTemplate:string;resultsTemplate:string}
const initialTelegram:TelegramConfig={chatId:'',topicId:'',proxyEnabled:false,proxyUrl:'',announce:true,polls:true,results:true,highlights:true,announcementTemplate:'{tournament} — {date}\n{maps}',pollTemplate:'{tournament} — {date}\nAre you ready?',resultsTemplate:'{tournament}\n{winner} — {score}'}
type State={roles:Role[];telegram:TelegramConfig;logs:AuditEntry[];saveRole:(role:Role,actor:string)=>boolean;deleteRole:(id:string,actor:string)=>void;saveTelegram:(patch:Partial<TelegramConfig>,actor:string)=>void}
const event=(actor:string,action:AuditAction,resource:AuditResource,target:string,before:string,after:string):AuditEntry=>({id:crypto.randomUUID(),date:new Date().toISOString(),actor,action,resource,target,before,after})
// Presentation-only state. No credentials, real authorization or external requests.
export const useSettingsPreviewStore=create<State>((set,get)=>({
 roles:[{id:'Administrator',name:'Administrator',description:'',system:true,permissions:[...permissions]},{id:'Player',name:'Player',description:'',system:true,permissions:['viewTournaments','viewPlayers','viewReports']},{id:'Organizer',name:'Organizer',description:'',system:false,permissions:['viewTournaments','createTournaments','editTournaments','startTournaments','viewPlayers','viewReports']}],
 telegram:initialTelegram,
 logs:[],
 saveRole:(role,actor)=>{
  const old=get().roles.find(r=>r.id===role.id)
  if(old?.system||!role.name.trim()||get().roles.some(r=>r.id!==role.id&&r.name.toLowerCase()===role.name.trim().toLowerCase()))return false
  const next={...role,name:role.name.trim(),system:false,permissions:permissions.filter(p=>role.permissions.includes(p))}
  set(s=>({roles:old?s.roles.map(r=>r.id===next.id?next:r):[...s.roles,next],logs:[event(actor,old?'updated':'created','roleResource',next.name,old?JSON.stringify(old,null,2):'',JSON.stringify(next,null,2)),...s.logs]}))
  return true
 },
 deleteRole:(id,actor)=>set(s=>{const role=s.roles.find(r=>r.id===id);return !role||role.system?s:{roles:s.roles.filter(r=>r.id!==id),logs:[event(actor,'deleted','roleResource',role.name,JSON.stringify(role,null,2),''),...s.logs]}}),
 saveTelegram:(patch,actor)=>set(s=>({telegram:{...s.telegram,...patch},logs:[event(actor,'configured','telegramResource','Telegram',JSON.stringify(Object.fromEntries(Object.keys(patch).map(k=>[k,k==='proxyUrl'?'[redacted]':s.telegram[k as keyof TelegramConfig]])),null,2),JSON.stringify({...patch,...('proxyUrl'in patch?{proxyUrl:'[redacted]'}:{})},null,2)),...s.logs]}))
}))
