#include <sourcemod>
#include <sdktools>
#include <sdkhooks>
#pragma newdecls required
public Plugin myinfo={name="Corleon utility research",author="Corleon",description="Observe grenade lifecycle and blind effects",version="0.1"};
char path[PLATFORM_MAX_PATH];
int tracked[2049],owner[2049];
bool Valid(int c){return c>0&&c<=MaxClients&&IsClientInGame(c)&&!IsClientSourceTV(c);}
public void OnPluginStart(){
 BuildPath(Path_SM,path,sizeof(path),"logs/corleon-utility-research.log");
 HookEvent("weapon_fire",Fire);HookEvent("player_hurt",Hurt);HookEvent("player_blind",Blind);
 HookEvent("hegrenade_detonate",Detonate);HookEvent("flashbang_detonate",Detonate);HookEvent("smokegrenade_detonate",Detonate);
 HookEvent("round_start",Round);HookEvent("round_end",Round);
 LogToFileEx(path,"ready");
}
public void Fire(Event e,const char[] n,bool b){
 char w[64];e.GetString("weapon",w,sizeof(w));
 if(!StrEqual(w,"hegrenade")&&!StrEqual(w,"flashbang")&&!StrEqual(w,"smokegrenade"))return;
 int u=e.GetInt("userid"),c=GetClientOfUserId(u);float p[3];
 if(!Valid(c))return;GetClientAbsOrigin(c,p);
 LogToFileEx(path,"throw tick=%d uid=%d team=%d weapon=%s x=%.3f y=%.3f z=%.3f",GetGameTickCount(),u,GetClientTeam(c),w,p[0],p[1],p[2]);
}
public void Hurt(Event e,const char[] n,bool b){
 char w[64];e.GetString("weapon",w,sizeof(w));if(!StrEqual(w,"hegrenade"))return;
 int a=e.GetInt("attacker"),v=e.GetInt("userid"),ac=GetClientOfUserId(a),vc=GetClientOfUserId(v);
 LogToFileEx(path,"he_hurt tick=%d attacker=%d victim=%d ateam=%d vteam=%d damage=%d health=%d",GetGameTickCount(),a,v,Valid(ac)?GetClientTeam(ac):0,Valid(vc)?GetClientTeam(vc):0,e.GetInt("dmg_health"),e.GetInt("health"));
}
public void Blind(Event e,const char[] n,bool b){
 int u=e.GetInt("userid"),c=GetClientOfUserId(u);if(!Valid(c))return;
 LogToFileEx(path,"blind tick=%d victim=%d team=%d duration=%.3f alpha=%.3f",GetGameTickCount(),u,GetClientTeam(c),GetEntPropFloat(c,Prop_Send,"m_flFlashDuration"),GetEntPropFloat(c,Prop_Send,"m_flFlashMaxAlpha"));
}
public void Detonate(Event e,const char[] n,bool b){
 LogToFileEx(path,"detonate tick=%d uid=%d event=%s x=%.3f y=%.3f z=%.3f",GetGameTickCount(),e.GetInt("userid"),n,e.GetFloat("x"),e.GetFloat("y"),e.GetFloat("z"));
}
public void Round(Event e,const char[] n,bool b){LogToFileEx(path,"%s tick=%d winner=%d reason=%d",n,GetGameTickCount(),e.GetInt("winner"),e.GetInt("reason"));}
public void OnEntityCreated(int e,const char[] cls){
 if(e<=MaxClients||e>=sizeof(tracked))return;
 if(StrEqual(cls,"hegrenade_projectile")||StrEqual(cls,"flashbang_projectile")||StrEqual(cls,"smokegrenade_projectile")){
 tracked[e]=EntIndexToEntRef(e);owner[e]=0;SDKHook(e,SDKHook_SpawnPost,Spawn);
 }
}
public void Spawn(int e){
 if(e>=sizeof(tracked))return;
 int c=-1;if(HasEntProp(e,Prop_Send,"m_hThrower"))c=GetEntPropEnt(e,Prop_Send,"m_hThrower");
 if(!Valid(c)&&HasEntProp(e,Prop_Send,"m_hOwnerEntity"))c=GetEntPropEnt(e,Prop_Send,"m_hOwnerEntity");
 if(Valid(c))owner[e]=GetClientUserId(c);
 char cls[64];GetEntityClassname(e,cls,sizeof(cls));
 LogToFileEx(path,"spawn tick=%d ref=%d uid=%d class=%s",GetGameTickCount(),tracked[e],owner[e],cls);
}
public void OnGameFrame(){
 if(GetGameTickCount()%8!=0)return;
 for(int e=MaxClients+1;e<sizeof(tracked);e++)if(tracked[e]&&EntRefToEntIndex(tracked[e])==e&&IsValidEntity(e)){
 if(owner[e]==0&&HasEntProp(e,Prop_Send,"m_hThrower")){int c=GetEntPropEnt(e,Prop_Send,"m_hThrower");if(Valid(c))owner[e]=GetClientUserId(c);}
 float p[3];GetEntPropVector(e,Prop_Data,"m_vecAbsOrigin",p);
 LogToFileEx(path,"position tick=%d ref=%d uid=%d x=%.3f y=%.3f z=%.3f",GetGameTickCount(),tracked[e],owner[e],p[0],p[1],p[2]);
 }
}
public void OnEntityDestroyed(int e){if(e>MaxClients&&e<sizeof(tracked)&&tracked[e]){LogToFileEx(path,"destroy tick=%d ref=%d uid=%d",GetGameTickCount(),tracked[e],owner[e]);tracked[e]=0;owner[e]=0;}}
