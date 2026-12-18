#pragma semicolon 1
#pragma newdecls required
#include <sourcemod>
#include <sdktools>
public Plugin myinfo={name="Corleon observer diagnostic",author="CorleonMatch",description="Observer and launcher handoff diagnostic",version="1.1"};
char lastProbe[80];
int probeUser;
Handle watch;
public void OnPluginStart() { RegServerCmd("cr_observers",Inspect); RegServerCmd("cr_observer_repair",Repair); RegServerCmd("cr_observer_watch",Watch); RegConsoleCmd("cr_join_probe",Probe); }
public Action Watch(int args) {
    Handle operations=FindPluginByFile("corleon_match.smx");char version[32];
    if(operations==null||!GetPluginInfo(operations,PlInfo_Version,version,sizeof(version))||!StrEqual(version,"1.3.0")) {
        PrintToServer("CROBS watch rejected: only the diagnosed operations 1.3.0 is supported");return Plugin_Handled;
    }
    if(watch==null)watch=CreateTimer(1.0,WatchTick,_,TIMER_REPEAT);
    PrintToServer("CROBS temporary unassigned-spectator repair enabled until plugin unload/server exit");
    return Plugin_Handled;
}
public Action WatchTick(Handle timer) {
    Handle operations=FindPluginByFile("corleon_match.smx");char version[32];
    if(operations==null||!GetPluginInfo(operations,PlInfo_Version,version,sizeof(version))||!StrEqual(version,"1.3.0")) { watch=null;return Plugin_Stop; }
    // Let normal roster admission run first. Never move a playing-team client.
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&!IsFakeClient(i)&&GetClientTeam(i)==0&&GetClientTime(i)>2.0)ChangeClientTeam(i,1);
    return Plugin_Continue;
}
public Action Probe(int client,int args) {
    if(client>0&&!IsFakeClient(client)&&args==1) { GetCmdArg(1,lastProbe,sizeof(lastProbe));probeUser=GetClientUserId(client); }
    return Plugin_Handled;
}
public Action Repair(int args) {
    // Narrow warmup repair for the diagnosed unassigned state. No player-team,
    // observer-property or camera-restriction changes; use the engine team path.
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&!IsFakeClient(i)&&GetClientTeam(i)==0) {
        ChangeClientTeam(i,1);
        PrintToServer("CROBS repaired userid=%d",GetClientUserId(i));
    }
    return Plugin_Handled;
}
public Action Inspect(int args) {
    PrintToServer("CROBS handoffUser=%d handoff=%s",probeUser,lastProbe);
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&!IsFakeClient(i)) {
        int target=GetEntPropEnt(i,Prop_Send,"m_hObserverTarget");
        PrintToServer("CROBS userid=%d team=%d alive=%d observer=%d mode=%d target=%d targetAlive=%d frozen=%d life=%d",GetClientUserId(i),GetClientTeam(i),IsPlayerAlive(i),IsClientObserver(i),GetEntProp(i,Prop_Send,"m_iObserverMode"),target,target>0&&target<=MaxClients&&IsClientInGame(target)&&IsPlayerAlive(target),(GetEntityFlags(i)&FL_FROZEN)!=0,GetEntProp(i,Prop_Send,"m_lifeState"));
    }
    return Plugin_Handled;
}
