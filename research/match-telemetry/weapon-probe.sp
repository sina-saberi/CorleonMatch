#include <sourcemod>
#include <sdktools>
#pragma newdecls required
public Plugin myinfo={name="Corleon weapon research",author="Corleon",description="Observe server weapon events",version="0.1"};
char path[PLATFORM_MAX_PATH];
public void OnPluginStart(){
 BuildPath(Path_SM,path,sizeof(path),"logs/corleon-weapon-research.log");
 HookEvent("weapon_fire",Fire);HookEvent("player_hurt",Hurt);HookEvent("player_death",Death);
 HookEventEx("bullet_impact",Impact);HookEventEx("weapon_reload",Reload);HookEvent("round_start",Round);HookEvent("round_end",Round);
 LogToFileEx(path,"ready");
}
public void Fire(Event e,const char[] n,bool b){char w[64];e.GetString("weapon",w,sizeof(w));LogToFileEx(path,"fire tick=%d uid=%d weapon=%s",GetGameTickCount(),e.GetInt("userid"),w);}
public void Hurt(Event e,const char[] n,bool b){char w[64];e.GetString("weapon",w,sizeof(w));LogToFileEx(path,"hurt tick=%d attacker=%d victim=%d weapon=%s damage=%d health=%d hitgroup=%d",GetGameTickCount(),e.GetInt("attacker"),e.GetInt("userid"),w,e.GetInt("dmg_health"),e.GetInt("health"),e.GetInt("hitgroup"));}
public void Death(Event e,const char[] n,bool b){char w[64];e.GetString("weapon",w,sizeof(w));LogToFileEx(path,"death tick=%d attacker=%d victim=%d weapon=%s headshot=%d",GetGameTickCount(),e.GetInt("attacker"),e.GetInt("userid"),w,e.GetBool("headshot"));}
public void Impact(Event e,const char[] n,bool b){LogToFileEx(path,"impact tick=%d uid=%d x=%.3f y=%.3f z=%.3f",GetGameTickCount(),e.GetInt("userid"),e.GetFloat("x"),e.GetFloat("y"),e.GetFloat("z"));}
public void Reload(Event e,const char[] n,bool b){LogToFileEx(path,"reload tick=%d uid=%d",GetGameTickCount(),e.GetInt("userid"));}
public void Round(Event e,const char[] n,bool b){LogToFileEx(path,"%s tick=%d winner=%d reason=%d",n,GetGameTickCount(),e.GetInt("winner"),e.GetInt("reason"));}
