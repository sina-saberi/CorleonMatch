// Isolated test compilation of the actual production plugin.
#include "../src/CorleonMatch.Agent/ServerPlugin/corleon_match.sp"
int checkVictim;
int lateVictim;
public void OnAllPluginsLoaded() {
    RegServerCmd("ws_spawns",CheckSpawns);
    RegServerCmd("ws_inputs",CheckInputs);
    RegServerCmd("ws_arm",ArmProtection);
    RegServerCmd("ws_expired",CheckExpired);
    RegServerCmd("ws_late_admission",LateAdmission);
    RegServerCmd("ws_late_check",CheckLateAdmission);
    RegServerCmd("ws_ready_death",ReadyDeath);
    RegServerCmd("ws_ready_death_check",CheckReadyDeath);
    RegServerCmd("ws_coverage",CheckCoverage);
    RegServerCmd("ws_nav_files",NavFiles);
    RegServerCmd("ws_badnav",BadNavigation);
}
public Action BadNavigation(int args) {
    char path[PLATFORM_MAX_PATH];BuildPath(Path_SM,path,sizeof(path),"configs/corleon/ws_bad_nav.bin");
    for(int scenario=0;scenario<5;scenario++) {
        ResetWarmupNavigation();
        File file=OpenFile(path,"wb");
        file.WriteInt32(scenario==0?0:0xFEEDFACE);file.WriteInt32(scenario==1?17:16);
        file.WriteInt32(1);file.WriteInt32(1);file.WriteInt8(1);file.WriteInt16(0);file.WriteInt8(0);
        file.WriteInt32(scenario==2?1000000:1);
        if(scenario==4) {
            file.WriteInt32(1);file.WriteInt32(0);file.WriteInt32(0x7fc00000);
            file.WriteInt32(0);file.WriteInt32(0);file.WriteInt32(0x42c80000);file.WriteInt32(0x42c80000);
            file.WriteInt32(0);file.WriteInt32(0);file.WriteInt32(0);
        }
        delete file;file=OpenFile(path,"rb");bool valid=ReadWarmupNav(file);delete file;
        WSCheck(!valid,"malformed or unsupported NAV is rejected");ClearWarmupNavigation();
    }
    DeleteFile(path);warmupNavAttempted=false;SeedWarmupPoints();return Plugin_Handled;
}
public Action NavFiles(int args) {
    char map[128],path[160];GetCurrentMap(map,sizeof(map));Format(path,sizeof(path),"maps/%s.nav",map);
    char paths[][]={"MOD","GAME","BSP"};
    for(int i=0;i<sizeof(paths);i++) {
        File file=OpenFile(path,"rb",true,paths[i]);int magic,version;
        if(file!=null){file.ReadInt32(magic);file.ReadInt32(version);PrintToServer("WS_FILE path=%s size=%d magic=%x version=%d",paths[i],file.Size(),magic,version);delete file;}
        else PrintToServer("WS_FILE path=%s unavailable",paths[i]);
    }
    PrintToServer("WS_FILE attempted=%d",warmupNavAttempted);return Plugin_Handled;
}
public Action LateAdmission(int args) {
    cfg.SetNum("warmupCombat",0);ClearSpawnProtection();
    lateVictim=WSPlayer();if(lateVictim==0)return Plugin_Handled;
    ForcePlayerSuicide(lateVictim);warmupSpawnTeam[lateVictim]=0;Admit(lateVictim);
    PrintToServer("WS_LATE userid=%d",GetClientUserId(lateVictim));return Plugin_Handled;
}
public Action CheckLateAdmission(int args) {
    WSCheck(lateVictim>0&&IsPlayerAlive(lateVictim)&&WarmupReady(lateVictim),"late admission spawns and becomes ready without deathmatch");
    return Plugin_Handled;
}
public Action ReadyDeath(int args) {
    if(lateVictim>0){ForcePlayerSuicide(lateVictim);Admit(lateVictim);}return Plugin_Handled;
}
public Action CheckReadyDeath(int args) {
    WSCheck(lateVictim>0&&!IsPlayerAlive(lateVictim)&&WarmupReady(lateVictim),"ready player death does not start a deathmatch respawn loop");
    return Plugin_Handled;
}
void WSCheck(bool pass,const char[] description) { PrintToServer("WS_CHECK %s %s",pass?"PASS":"FAIL",description); }
int WSPlayer() { for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsFakeClient(i)&&slots[i]>=0&&IsPlayerAlive(i))return i;return 0; }
public Action CheckSpawns(int args) {
    int client=WSPlayer();if(client==0){WSCheck(false,"player exists");return Plugin_Handled;}
    float first[3],point[3],spread;
    bool safe=true;
    for(int i=0;i<12;i++) {
        CS_RespawnPlayer(client);GetClientAbsOrigin(client,point);
        if(i==0)first=point;
        float distance=GetVectorDistance(first,point);if(distance>spread)spread=distance;
        if(!WarmupHullClear(point))safe=false;
    }
    WSCheck(warmupPointCount>8||(warmupNavReachable!=null&&warmupNavReachable.Length>8),"spawn sources extend beyond original team spawns");
    WSCheck(safe,"all sampled spawns have clear player hulls");
    WSCheck(spread>128.0,"repeated respawns use different map positions");
    PrintToServer("WS_POOL count=%d spread=%.1f",warmupPointCount,spread);
    return Plugin_Handled;
}
public Action CheckCoverage(int args) {
    int client=WSPlayer();if(client==0)return Plugin_Handled;
    PrintToServer("WS_NAV areas=%d reachable=%d",warmupNavAreas==null?0:warmupNavAreas.Length,warmupNavReachable==null?0:warmupNavReachable.Length);
    WSCheck(warmupNavReachable!=null&&warmupNavReachable.Length>100,"stock map has map-wide reachable navigation");
    int away,bins;float furthest;bool safe=true;
    StringMap cells=new StringMap();
    for(int sample=0;sample<96;sample++) {
        CS_RespawnPlayer(client);float point[3];GetClientAbsOrigin(client,point);
        if(!WarmupHullClear(point))safe=false;
        float nearest=100000.0;char classes[][]={"info_player_terrorist","info_player_counterterrorist"};
        for(int c=0;c<sizeof(classes);c++) {
            int entity=-1;
            while((entity=FindEntityByClassname(entity,classes[c]))!=-1) {
                float origin[3];GetEntPropVector(entity,Prop_Data,"m_vecAbsOrigin",origin);
                float distance=GetVectorDistance(point,origin);if(distance<nearest)nearest=distance;
            }
        }
        if(nearest>512.0)away++;
        if(nearest>furthest)furthest=nearest;
        char key[48];Format(key,sizeof(key),"%d,%d",RoundToFloor(point[0]/512.0),RoundToFloor(point[1]/512.0));int existing;
        if(!cells.GetValue(key,existing)){cells.SetValue(key,1);bins++;}
    }
    WSCheck(safe,"all 96 stock-map samples have standing clearance");
    WSCheck(away>=32,"at least one third of spawns are beyond both team spawn zones");
    WSCheck(bins>=8,"spawns cover at least eight distinct map cells");
    PrintToServer("WS_COVERAGE samples=96 away=%d cells=%d furthest=%.1f",away,bins,furthest);
    delete cells;return Plugin_Handled;
}
public Action CheckInputs(int args) {
    int client=WSPlayer();if(client==0)return Plugin_Handled;
    int inputs[]={IN_FORWARD,IN_ATTACK,IN_ATTACK2,IN_USE,IN_RELOAD,IN_JUMP};
    float velocity[3];
    for(int i=0;i<sizeof(inputs);i++) {
        spawnProtectionUntil[client]=GetGameTime()+5.0;ObserveWarmupInput(client,inputs[i],0,velocity);
        WSCheck(!SpawnProtected(client),"interaction ends protection");
    }
    spawnProtectionUntil[client]=GetGameTime()+5.0;ObserveWarmupInput(client,0,1,velocity);
    WSCheck(!SpawnProtected(client),"weapon switch ends protection");
    spawnProtectionUntil[client]=GetGameTime()+5.0;ObserveWarmupInput(client,0,0,velocity);
    WSCheck(SpawnProtected(client),"idle input keeps protection");
    int health=GetClientHealth(client);SDKHooks_TakeDamage(client,0,0,10.0,DMG_GENERIC,-1,NULL_VECTOR,NULL_VECTOR,false);
    WSCheck(GetClientHealth(client)==health,"actual damage hook blocks damage while protected");
    return Plugin_Handled;
}
public Action ArmProtection(int args) {
    checkVictim=WSPlayer();if(checkVictim==0)return Plugin_Handled;
    spawnProtectionUntil[checkVictim]=GetGameTime()+5.0;
    PrintToServer("WS_ARM protected=%d",SpawnProtected(checkVictim));return Plugin_Handled;
}
public Action CheckExpired(int args) {
    WSCheck(checkVictim>0&&!SpawnProtected(checkVictim),"protection expires after five seconds");
    if(checkVictim>0&&IsPlayerAlive(checkVictim)) {
        int health=GetClientHealth(checkVictim);SDKHooks_TakeDamage(checkVictim,0,0,10.0,DMG_GENERIC,-1,NULL_VECTOR,NULL_VECTOR,false);
        WSCheck(GetClientHealth(checkVictim)<health,"damage applies after protection ends");
    }
    return Plugin_Handled;
}
