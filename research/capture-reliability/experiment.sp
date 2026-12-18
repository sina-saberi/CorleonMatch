#pragma semicolon 1
#pragma newdecls required
#include <sourcemod>
#include <sdktools>
#include <sdkhooks>
#include <cstrike>
public Plugin myinfo={name="Corleon isolated capture experiment",author="CorleonMatch",description="Research only; never deploy with Agent",version="1.0"};
int shooter, target, remaining, untilTick;
bool miss, automatic;
public void OnPluginStart() {
    RegServerCmd("cr_engine",Engine);RegServerCmd("cr_setup",Setup);RegServerCmd("cr_finishround",Finish);
    HookEvent("weapon_fire",Fire);HookEvent("player_hurt",Hurt);
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i))OnClientPutInServer(i);
}
public void OnClientPutInServer(int client) {
    bool fire=SDKHookEx(client,SDKHook_FireBulletsPost,Bullets);
    bool trace=SDKHookEx(client,SDKHook_TraceAttackPost,Trace);
    LogToGame("CRTEST capability uid=%d firePost=%d tracePost=%d",GetClientUserId(client),fire,trace);
}
public Action Setup(int args) {
    if(args!=3)return Plugin_Handled;
    shooter=0;target=0;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsFakeClient(i)&&!IsClientSourceTV(i)&&GetClientTeam(i)>1) {
        if(shooter==0)shooter=i;else if(GetClientTeam(i)!=GetClientTeam(shooter)){target=i;break;}
    }
    if(shooter==0||target==0){PrintToServer("CRTEST no opponents");return Plugin_Handled;}
    if(!IsPlayerAlive(shooter))CS_RespawnPlayer(shooter);
    if(!IsPlayerAlive(target))CS_RespawnPlayer(target);
    char weapon[40],mode[20],count[12];GetCmdArg(1,weapon,sizeof(weapon));GetCmdArg(2,mode,sizeof(mode));GetCmdArg(3,count,sizeof(count));
    for(int slot=0;slot<5;slot++){int entity;while((entity=GetPlayerWeaponSlot(shooter,slot))!=-1){RemovePlayerItem(shooter,entity);AcceptEntityInput(entity,"Kill");}}
    int gun=GivePlayerItem(shooter,weapon);if(gun==-1)return Plugin_Handled;EquipPlayerWeapon(shooter,gun);
    SetEntProp(gun,Prop_Send,"m_iClip1",30);SetEntityHealth(target,10000);
    SetEntProp(target,Prop_Send,"m_ArmorValue",0);SetEntProp(target,Prop_Send,"m_bHasHelmet",0);
    float position[3],angle[3],velocity[3];GetClientAbsOrigin(shooter,position);
    position[0]+=120.0;angle[1]=180.0;TeleportEntity(target,position,angle,velocity);
    miss=StrEqual(mode,"miss");automatic=StrEqual(mode,"auto");remaining=StringToInt(count);untilTick=GetGameTickCount()+600;
    LogToGame("CRTEST begin shooter=%d target=%d weapon=%s mode=%s expectedFireEvents=%d",GetClientUserId(shooter),GetClientUserId(target),weapon,mode,remaining);
    return Plugin_Handled;
}
public Action OnPlayerRunCmd(int client,int &buttons,int &impulse,float vel[3],float angles[3],int &weapon) {
    if(client!=shooter||remaining<=0)return Plugin_Continue;
    if(GetGameTickCount()>untilTick){remaining=0;LogToGame("CRTEST timeout");return Plugin_Continue;}
    angles[0]=miss?-70.0:0.0;angles[1]=0.0;angles[2]=0.0;vel[0]=0.0;vel[1]=0.0;vel[2]=0.0;
    if(automatic||GetGameTickCount()%20==0)buttons|=IN_ATTACK;else buttons&=~IN_ATTACK;
    return Plugin_Changed;
}
public void Fire(Event e,const char[] name,bool broadcast) {
    if(GetClientOfUserId(e.GetInt("userid"))!=shooter||remaining<=0)return;
    remaining--;int gun=GetEntPropEnt(shooter,Prop_Send,"m_hActiveWeapon");
    LogToGame("CRTEST fire tick=%d remaining=%d clip=%d",GetGameTickCount(),remaining,gun>0?GetEntProp(gun,Prop_Send,"m_iClip1"):-1);
}
public void Hurt(Event e,const char[] name,bool broadcast) {LogToGame("CRTEST hurt tick=%d attacker=%d victim=%d damage=%d",GetGameTickCount(),e.GetInt("attacker"),e.GetInt("userid"),e.GetInt("dmg_health"));}
public void Bullets(int client,int shots,const char[] weapon) {LogToGame("CRTEST bulletsPost tick=%d uid=%d count=%d weapon=%s",GetGameTickCount(),GetClientUserId(client),shots,weapon);}
public void Trace(int victim,int attacker,int inflictor,float damage,int type,int ammo,int hitbox,int hitgroup) {LogToGame("CRTEST tracePost tick=%d attacker=%d victim=%d damage=%.3f",GetGameTickCount(),attacker>0&&attacker<=MaxClients?GetClientUserId(attacker):0,GetClientUserId(victim),damage);}
public Action Finish(int args) {remaining=0;for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsFakeClient(i)&&!IsClientSourceTV(i)&&GetClientTeam(i)==2&&IsPlayerAlive(i))ForcePlayerSuicide(i);return Plugin_Handled;}

public Action Engine(int args) {
    GameData data=new GameData("corleon_match.games");
    char keys[][]={"Corleon_TickInterval","Corleon_MaxClients","Corleon_IsDedicated"};
    for(int i=0;i<sizeof(keys);i++) {
        StartPrepSDKCall(SDKCall_Server);PrepSDKCall_SetFromConf(data,SDKConf_Virtual,keys[i]);
        PrepSDKCall_SetReturnInfo(i==0?SDKType_Float:SDKType_PlainOldData,SDKPass_Plain);
        Handle call=EndPrepSDKCall();
        if(i==0)PrintToServer("CRTEST interval=%.8f expected=%.8f",view_as<float>(SDKCall(call)),GetTickInterval());
        else PrintToServer("CRTEST key=%s result=%d MaxClients=%d dedicated=%d",keys[i],SDKCall(call),MaxClients,IsDedicatedServer());
        delete call;
    }
    delete data;return Plugin_Handled;
}
