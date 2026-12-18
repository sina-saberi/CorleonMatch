// Isolated native acceptance only. Never deploy this fixture to an Agent server.
#include "../src/CorleonMatch.Agent/ServerPlugin/corleon_match.sp"
int labStarts, labLateFire, labLateHurt, labLateDeath;
public void OnAllPluginsLoaded() {
    RegServerCmd("ff_win",FinishFixtureRound);
    RegServerCmd("ff_probe",ProbeDrain);
    RegServerCmd("ff_complete",ProbeComplete);
    RegServerCmd("ff_ready",FixtureReady);
    RegServerCmd("ff_commence",FixtureCommence);
    HookEvent("round_start",FixtureStart);
    HookEvent("weapon_fire",FixtureFire);
    HookEvent("player_hurt",FixtureHurt);
    HookEvent("player_death",FixtureDeath);
}
void CheckFrame(bool passed,const char[] label) { PrintToServer("FF_CHECK %s %s",passed?"PASS":"FAIL",label); }
public void FixtureStart(Event event,const char[] name,bool broadcast) { if(StrEqual(phase,"Live"))labStarts++; }
public void FixtureFire(Event event,const char[] name,bool broadcast) { if(FinalCombatLocked())labLateFire++; }
public void FixtureHurt(Event event,const char[] name,bool broadcast) { if(FinalCombatLocked())labLateHurt++; }
public void FixtureDeath(Event event,const char[] name,bool broadcast) { if(FinalCombatLocked())labLateDeath++; }
public Action FixtureReady(int args) {
    int alive;for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i))alive++;
    PrintToServer("FF_READY commenced=%d alive=%d expected=%d",gameCommenced,alive,count);return Plugin_Handled;
}
public Action FixtureCommence(int args) {
    if(StrEqual(phase,"Warmup")&&!gameCommenced)CS_TerminateRound(1.0,CSRoundEnd_GameStart);
    return Plugin_Handled;
}
public Action FinishFixtureRound(int args) {
    if(!StrEqual(phase,"Live")) { PrintToServer("FF_WAIT phase=%s",phase);return Plugin_Handled; }
    int attacker=0,losing=alpha+bravo<switchAfter?2:3;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i)&&GetClientTeam(i)!=losing){attacker=i;break;}
    if(attacker==0){PrintToServer("FF_WAIT no living attacker");return Plugin_Handled;}
    int gun=GetEntPropEnt(attacker,Prop_Send,"m_hActiveWeapon");
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i)&&GetClientTeam(i)==losing)
        SDKHooks_TakeDamage(i,attacker,attacker,500.0,DMG_BULLET,gun,NULL_VECTOR,NULL_VECTOR,false);
    PrintToServer("FF_WIN tick=%d",GetGameTickCount());return Plugin_Handled;
}
public Action ProbeDrain(int args) {
    CheckFrame(StrEqual(phase,"Finalizing"),"finalization entered");
    CheckFrame(!SDKCall(isPaused),"engine runs during SourceTV drain");
    int client=0;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i)){client=i;break;}
    if(client==0){CheckFrame(false,"living survivor available");return Plugin_Handled;}
    CheckFrame(GetEntityMoveType(client)==MOVETYPE_NONE,"survivor movement locked");
    CheckFrame(GetEntPropFloat(client,Prop_Send,"m_flNextAttack")>GetGameTime(),"weapon cooldown locks firing");
    int health=GetClientHealth(client);SDKHooks_TakeDamage(client,0,0,500.0,DMG_GENERIC,-1,NULL_VECTOR,NULL_VECTOR,false);
    CheckFrame(IsPlayerAlive(client)&&GetClientHealth(client)==health,"world damage blocked during drain");
    int buttons=IN_ATTACK|IN_ATTACK2|IN_USE|IN_FORWARD,impulse=100,weapon=1,subtype,cmdnum,tickcount,seed,mouse[2];
    float velocity[3]={100.0,100.0,100.0},angles[3];
    Action changed=OnPlayerRunCmd(client,buttons,impulse,velocity,angles,weapon,subtype,cmdnum,tickcount,seed,mouse);
    CheckFrame(changed==Plugin_Changed&&buttons==0&&impulse==0&&weapon==0&&velocity[0]==0.0&&velocity[1]==0.0&&velocity[2]==0.0,"attack use and movement inputs blocked");
    CheckFrame(CS_OnBuyCommand(client,"ak47")==Plugin_Handled,"purchases blocked during drain");
    CheckFrame(CanUse(client,GetEntPropEnt(client,Prop_Send,"m_hActiveWeapon"))==Plugin_Handled,"weapon pickup blocked during drain");
    PrintToServer("FF_PROBE tick=%d start=%d required=%d",GetGameTickCount(),finalizationTick,finalizationDrainTicks);
    return Plugin_Handled;
}
public Action ProbeComplete(int args) {
    CheckFrame(StrEqual(phase,"MapComplete")&&!recording,"recording closed before map completion");
    CheckFrame(SDKCall(isPaused),"engine pauses after recording closes");
    CheckFrame(GetGameTickCount()-finalizationTick>=finalizationDrainTicks,"full drain advanced engine ticks");
    CheckFrame(labStarts==rounds&&alpha==rounds&&bravo==0,"exactly configured rounds without extra start");
    CheckFrame(labLateFire==0&&labLateHurt==0&&labLateDeath==0,"no post-match fire damage or deaths");
    ReleaseFinalPlayers();
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i)) {
        CheckFrame(GetEntityMoveType(i)!=MOVETYPE_NONE&&GetEntPropFloat(i,Prop_Send,"m_flNextAttack")<GetGameTime()+5.0,"release restores movement and attack cooldown");break;
    }
    PrintToServer("FF_DONE starts=%d lateFire=%d lateHurt=%d lateDeath=%d",labStarts,labLateFire,labLateHurt,labLateDeath);
    return Plugin_Handled;
}
