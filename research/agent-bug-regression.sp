// Isolated native fixtures only. Never install on a tournament server.
// Includes production code so cleanup and halftime tests exercise the real functions.
#include "../src/CorleonMatch.Agent/ServerPlugin/corleon_match.sp"

public void OnAllPluginsLoaded() {
    RegServerCmd("lab_equipment",LabEquipment);
    RegServerCmd("lab_halftime",LabHalftime);
    RegServerCmd("lab_pause_timer",LabPauseTimer);
    RegServerCmd("lab_observer_cycle",LabObserverCycle);
}
void Check(bool passed,const char[] label) {
    PrintToServer("LAB_CHECK %s %s",passed?"PASS":"FAIL",label);
}
int FixtureWeapon(const char[] name) {
    int entity=CreateEntityByName(name);DispatchSpawn(entity);return entity;
}
public Action LabEquipment(int args) {
    if(!loaded||!StrEqual(phase,"Warmup"))return Plugin_Handled;
    int gun=FixtureWeapon("weapon_ak47"),ref=EntIndexToEntRef(gun);
    CleanWarmupFloor();CreateTimer(0.1,CheckUnowned,ref,TIMER_FLAG_NO_MAPCHANGE);
    int bomb=FixtureWeapon("weapon_c4");ref=EntIndexToEntRef(bomb);
    CleanWarmupFloor();Check(EntRefToEntIndex(ref)!=INVALID_ENT_REFERENCE,"warmup sweep preserves C4");
    AcceptEntityInput(bomb,"Kill");
    for(int client=1;client<=MaxClients;client++)if(IsClientInGame(client)&&slots[client]>=0&&IsPlayerAlive(client)) {
        int held=GetPlayerWeaponSlot(client,0);
        if(held==-1)held=GivePlayerItem(client,"weapon_ak47");
        ref=EntIndexToEntRef(held);CleanWarmupFloor();
        Check(EntRefToEntIndex(ref)!=INVALID_ENT_REFERENCE,"held warmup gun preserved");
        CS_DropWeapon(client,held,true,false);
        CreateTimer(1.5,CheckDrop,ref,TIMER_FLAG_NO_MAPCHANGE);
        // A real native death exercises the post-death sweep/respawn path.
        ForcePlayerSuicide(client);
        break;
    }
    return Plugin_Handled;
}
public Action CheckUnowned(Handle timer,any ref) {
    Check(EntRefToEntIndex(ref)==INVALID_ENT_REFERENCE,"unowned warmup gun removed");
    return Plugin_Stop;
}
public Action CheckDrop(Handle timer,any ref) {
    Check(EntRefToEntIndex(ref)==INVALID_ENT_REFERENCE,"native bot drop removed");
    int unowned=0,weapon=-1;
    while((weapon=FindEntityByClassname(weapon,"weapon_*"))!=-1) {
        char name[64];GetEntityClassname(weapon,name,sizeof(name));
        if(!StrEqual(name,"weapon_c4")&&GetEntPropEnt(weapon,Prop_Send,"m_hOwnerEntity")<=0)unowned++;
    }
    Check(unowned==0,"death and respawn leave no unowned guns");
    return Plugin_Stop;
}
public Action LabHalftime(int args) {
    if(!loaded||!StrEqual(phase,"Warmup"))return Plugin_Handled;
    // No cm_start, Live phase, recording, backend run or official result.
    strcopy(phase,sizeof(phase),"Prepared");alpha=switchAfter;bravo=0;
    SwitchHalftime();
    CreateTimer(0.1,CheckBomb,_,TIMER_FLAG_NO_MAPCHANGE);
    Check(halftimeComplete,"all roster members switched and alive");
    int gun=FixtureWeapon("weapon_m4a1"),ref=EntIndexToEntRef(gun);
    CleanWarmupFloor();Check(EntRefToEntIndex(ref)!=INVALID_ENT_REFERENCE,"cleanup disabled outside warmup");
    AcceptEntityInput(gun,"Kill");
    return Plugin_Handled;
}
public Action CheckBomb(Handle timer) {
    int bomb=-1,total=0,valid=0;
    while((bomb=FindEntityByClassname(bomb,"weapon_c4"))!=-1) {
        total++;int owner=GetEntPropEnt(bomb,Prop_Send,"m_hOwnerEntity");
        if(owner>0&&owner<=MaxClients&&slots[owner]>=0&&GetClientTeam(owner)==2&&IsPlayerAlive(owner))valid++;
    }
    Check(total==1&&valid==1,"halftime assigns exactly one C4 to a living T");
    return Plugin_Stop;
}
public Action LabPauseTimer(int args) {
    IntCvar("sv_pausable",1); // The production cm_start command sets this.
    SDKCall(setPaused,true);Check(SDKCall(isPaused),"native engine pause confirmed");
    CreateTimer(2.0,CheckPausedTimer,_,TIMER_FLAG_NO_MAPCHANGE);
    return Plugin_Handled;
}
public Action CheckPausedTimer(Handle timer) {
    Check(SDKCall(isPaused),"drain timer runs while engine remains paused");
    SDKCall(setPaused,false);PrintToServer("LAB_PAUSE_TIMER_DONE");return Plugin_Stop;
}
public Action LabObserverCycle(int args) {
    // Requires an isolated roster with three Alpha bots and one Bravo bot.
    if(!loaded||!StrEqual(phase,"Warmup"))return Plugin_Handled;
    int teammates[3],found=0,enemy=0;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i)) {
        if(GetClientTeam(i)==3&&found<3)teammates[found++]=i;
        else if(GetClientTeam(i)==2)enemy=i;
    }
    if(found!=3||enemy==0) { Check(false,"fixture requires three living CT roster bots and one T");return Plugin_Handled; }
    strcopy(phase,sizeof(phase),"Prepared");
    int observer=teammates[0],first=teammates[1],second=teammates[2];
    ForcePlayerSuicide(observer);
    SetEntPropEnt(observer,Prop_Send,"m_hObserverTarget",first);
    CycleTeammateTarget(observer,1);
    Check(GetEntPropEnt(observer,Prop_Send,"m_hObserverTarget")==second,"next reaches another living teammate");
    CycleTeammateTarget(observer,1);
    Check(GetEntPropEnt(observer,Prop_Send,"m_hObserverTarget")==first,"next wraps without selecting the enemy");
    CycleTeammateTarget(observer,-1);
    Check(GetEntPropEnt(observer,Prop_Send,"m_hObserverTarget")==second,"previous cycles teammates in reverse");
    SetEntPropEnt(observer,Prop_Send,"m_hObserverTarget",enemy);
    CycleTeammateTarget(observer,1);
    Check(ValidTeammateTarget(observer,GetEntPropEnt(observer,Prop_Send,"m_hObserverTarget")),"enemy target repairs to a teammate");
    Check(GetEntProp(observer,Prop_Send,"m_iObserverMode")==4,"cycling remains first person");
    ForcePlayerSuicide(second);
    CycleTeammateTarget(observer,1);
    Check(GetEntPropEnt(observer,Prop_Send,"m_hObserverTarget")==first,"dead teammate is skipped");
    return Plugin_Handled;
}
