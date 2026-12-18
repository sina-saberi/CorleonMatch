#pragma semicolon 1
#pragma newdecls required
#include <sourcemod>
#include <sdktools>
#include <sdkhooks>
#include <cstrike>
public Plugin myinfo = { name="CorleonMatch Operations", author="CorleonMatch", description="CS:S tournament control and evidence", version="1.3.1" };
Handle setPaused,isPaused,tickInterval,maxClients,isDedicated;
KeyValues cfg;
char run[40], phase[24]="Idle", rosterId[32][128], names[32][80], allowed[512], banned[512];
bool waitForHuman;
int teams[32], steamAccounts[32], slots[MAXPLAYERS+1], count, pending=-1, pendingTicks, seq, mapIndex, alpha, bravo, rounds, switchAfter;
bool bots[32], loaded, recording, switchPending, gameCommenced;
int captureSession, captureSequence, captureRound, lastFire[MAXPLAYERS+1], lastFireTick[MAXPLAYERS+1];
bool captureOpen;
int roundSerial;
bool halftimeComplete;
public void OnPluginStart() {
    if(GetEngineVersion()!=Engine_CSS) SetFailState("Counter-Strike: Source required");
    GameData data=new GameData("corleon_match.games");
    if(data==null)SetFailState("Corleon pause gamedata is required");
    setPaused=ServerCall(data,"Corleon_SetPaused",true,SDKType_PlainOldData,false);
    isPaused=ServerCall(data,"Corleon_IsPaused",false,SDKType_Bool,true);
    tickInterval=ServerCall(data,"Corleon_TickInterval",false,SDKType_Float,true);
    maxClients=ServerCall(data,"Corleon_MaxClients",false,SDKType_PlainOldData,true);
    isDedicated=ServerCall(data,"Corleon_IsDedicated",false,SDKType_Bool,true);
    delete data;
    if(setPaused==null||isPaused==null||tickInterval==null||maxClients==null||isDedicated==null)SetFailState("Corleon engine pause interface unavailable");
    RegServerCmd("cm_load",Load); RegServerCmd("cm_status",Status); RegServerCmd("cm_roster",Roster);
    RegServerCmd("cm_warmup",Warmup); RegServerCmd("cm_start",Start); RegServerCmd("cm_pause",Pause); RegServerCmd("cm_resume",Resume); RegServerCmd("cm_stop",Stop);
    HookEvent("round_start",RoundStart); HookEvent("round_end",RoundEnd); HookEvent("player_death",Death); HookEvent("player_spawn",Spawn);
    CaptureHooks();
    AddCommandListener(Join,"jointeam");
    AddCommandListener(ClientPause,"pause");AddCommandListener(ClientPause,"setpause");AddCommandListener(ClientPause,"unpause");
    CreateTimer(1.0,Tick,_,TIMER_REPEAT);
    for(int i=1;i<=MaxClients;i++) { slots[i]=-1; if(IsClientInGame(i)) SDKHook(i,SDKHook_WeaponCanUse,CanUse); }
}
Handle ServerCall(GameData data,const char[] key,bool argument,SDKType result,bool returns) {
    StartPrepSDKCall(SDKCall_Server);
    if(!PrepSDKCall_SetFromConf(data,SDKConf_Virtual,key))return null;
    if(argument)PrepSDKCall_AddParameter(SDKType_Bool,SDKPass_Plain);
    if(returns)PrepSDKCall_SetReturnInfo(result,SDKPass_Plain);
    return EndPrepSDKCall();
}
void IntCvar(const char[] name,int value) { ConVar c=FindConVar(name); if(c!=null)c.IntValue=value; }
void FloatCvar(const char[] name,float value) { ConVar c=FindConVar(name); if(c!=null)c.FloatValue=value; }
void ChangePhase(const char[] value) { strcopy(phase,sizeof(phase),value); seq++; LogToGame("CORLEON run=%s map=%d seq=%d phase=%s alpha=%d bravo=%d",run,mapIndex,seq,phase,alpha,bravo); }
int Side(int slot) { return alpha+bravo>=switchAfter ? (teams[slot]==3?2:3) : teams[slot]; }
public void OnMapStart() { roundSerial=0;halftimeComplete=false; gameCommenced=false;loaded=false; recording=false; pending=-1; waitForHuman=false; strcopy(phase,sizeof(phase),"Idle"); for(int i=1;i<=MaxClients;i++)slots[i]=-1; }
public Action Load(int args) {
    if(args!=1 || (loaded && !StrEqual(phase,"MapComplete"))) { PrintToServer("CM_ERROR already configured or missing config"); return Plugin_Handled; }
    // SourceTV reserves an additional engine slot outside SourceMod's playable limit.
    int engineSlots=SDKCall(maxClients);ConVar sourceTv=FindConVar("tv_enable");
    bool slotsMatch=engineSlots==MaxClients || (sourceTv!=null && sourceTv.BoolValue && engineSlots==MaxClients+1);
    if(FloatAbs(view_as<float>(SDKCall(tickInterval))-GetTickInterval())>0.00001 || !slotsMatch || !SDKCall(isDedicated)) { PrintToServer("CM_ERROR Unsupported engine pause interface; update Corleon gamedata for this CS:S build");return Plugin_Handled; }
    char key[80],path[PLATFORM_MAX_PATH]; GetCmdArg(1,key,sizeof(key));
    for(int i=0;i<strlen(key);i++) if(!IsCharAlpha(key[i])&&!IsCharNumeric(key[i])&&key[i]!='_') return Plugin_Handled;
    BuildPath(Path_SM,path,sizeof(path),"configs/corleon/%s.cfg",key);
    delete cfg; cfg=new KeyValues("CorleonMatch");
    if(!cfg.ImportFromFile(path)) { PrintToServer("CM_ERROR config not found"); return Plugin_Handled; }
    if(StrEqual(phase,"MapComplete")) SDKCall(setPaused,false);
    cfg.GetString("run",run,sizeof(run)); mapIndex=cfg.GetNum("mapIndex"); seq=cfg.GetNum("sequence");
    halftimeComplete=false;
    rounds=cfg.GetNum("rounds",16); switchAfter=cfg.GetNum("switchAfter",8); alpha=0;bravo=0;
    cfg.GetString("allowed",allowed,sizeof(allowed)); cfg.GetString("banned",banned,sizeof(banned));
    count=0; cfg.JumpToKey("roster");
    if(cfg.GotoFirstSubKey()) { do { if(count>=32) break;
        char gameId[32];
        int steamId[2];
        cfg.GetString("id",rosterId[count],128);
        cfg.GetString("gameId",gameId,sizeof(gameId));
        cfg.GetString("name",names[count],80);
        // The roster stores SteamID64 for a public individual account. SourcePawn returns the low word first.
        steamAccounts[count] = 0;
        if (strlen(gameId) == 17 && StringToInt64(gameId, steamId) == 17 && steamId[1] == 0x01100001)
            steamAccounts[count] = steamId[0];
        teams[count]=cfg.GetNum("team"); bots[count]=cfg.GetNum("bot")!=0; count++;
    } while(cfg.GotoNextKey()); }
    cfg.Rewind(); loaded=true; recording=false;switchPending=false; pending=-1;
    IntCvar("mp_autoteambalance",0); IntCvar("mp_limitteams",0); IntCvar("bot_quota",0); IntCvar("bot_auto_vacate",0); IntCvar("bot_join_after_player",0);
    ConVar quota=FindConVar("bot_quota_mode"); if(quota!=null)quota.SetString("normal");
    ServerCommand("bot_kick"); ServerExecute();
    for(int i=1;i<=MaxClients;i++) { slots[i]=-1; if(IsClientInGame(i)&&!IsFakeClient(i)) Admit(i); }
    ChangePhase("Prepared"); return Plugin_Handled;
}
public Action Status(int args) {
    char map[128]; GetCurrentMap(map,sizeof(map));
    int tick=GetGameTickCount(),players=0;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&GetClientTeam(i)>1)players++;
    PrintToServer("CM_STATE {\"runId\":\"%s\",\"phase\":\"%s\",\"mapIndex\":%d,\"sequence\":%d,\"alpha\":%d,\"bravo\":%d,\"map\":\"%s\",\"recording\":%s,\"engineTime\":%.3f,\"paused\":%s,\"snapshotTick\":%d,\"roundSerial\":%d,\"playerCount\":%d,\"halftimeComplete\":%s}",run,phase,mapIndex,seq,alpha,bravo,map,recording?"true":"false",GetGameTime(),loaded&&SDKCall(isPaused)?"true":"false",tick,roundSerial,players,halftimeComplete?"true":"false");
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&GetClientTeam(i)>1)
        PrintToServer("CM_PLAYER_STATE {\"runId\":\"%s\",\"mapIndex\":%d,\"snapshotTick\":%d,\"roundSerial\":%d,\"playerId\":\"%s\",\"userId\":%d,\"serial\":%d,\"team\":%d,\"alive\":%s}",run,mapIndex,tick,roundSerial,rosterId[slots[i]],GetClientUserId(i),GetClientSerial(i),GetClientTeam(i),IsPlayerAlive(i)?"true":"false");
    return Plugin_Handled;
}
public Action Roster(int args) {
    for(int i=1;i<=MaxClients;i++) if(IsClientInGame(i)&&slots[i]>=0)
        PrintToServer("CM_PLAYER {\"playerId\":\"%s\",\"userId\":%d,\"slot\":%d,\"team\":%d,\"bot\":%s}",rosterId[slots[i]],GetClientUserId(i),i,GetClientTeam(i),IsFakeClient(i)?"true":"false");
    return Plugin_Handled;
}
public Action Warmup(int args) {
    if(!loaded||!StrEqual(phase,"Prepared")||cfg.GetNum("warmupEnabled",1)==0) return Plugin_Handled;
    if(recording) { ServerCommand("tv_stoprecord"); ServerExecute(); recording=false; }
    IntCvar("mp_friendlyfire",cfg.GetNum("warmupFriendlyFire")); IntCvar("mp_freezetime",0); IntCvar("mp_startmoney",16000);
    ChangePhase("Warmup"); ServerCommand("mp_restartgame 1"); ServerExecute(); return Plugin_Handled;
}
public Action Start(int args) {
    if(!loaded||!StrEqual(phase,"Warmup")) { PrintToServer("CM_ERROR Start warmup before starting the official match"); return Plugin_Handled; }
    bool sourceTv=false;for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsClientSourceTV(i))sourceTv=true;
    if(!sourceTv) { PrintToServer("CM_ERROR SourceTV is not connected");return Plugin_Handled; }
    for(int s=0;s<count;s++) { bool present=false; for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]==s)present=true;
        if(!present) { PrintToServer("CM_ERROR roster is not fully connected"); return Plugin_Handled; } }
    IntCvar("mp_friendlyfire",cfg.GetNum("friendlyFire")); IntCvar("mp_freezetime",cfg.GetNum("freezeTime"));
    FloatCvar("mp_roundtime",float(cfg.GetNum("roundTime"))/60.0); FloatCvar("mp_buytime",float(cfg.GetNum("buyTime"))/60.0);
    IntCvar("mp_c4timer",cfg.GetNum("bombTime")); IntCvar("mp_startmoney",cfg.GetNum("startMoney"));
    IntCvar("mp_maxrounds",0); IntCvar("mp_winlimit",0); IntCvar("mp_timelimit",0); IntCvar("sv_pausable",1);
    alpha=0;bravo=0; CS_SetTeamScore(2,0); CS_SetTeamScore(3,0);
    char demo[160]; Format(demo,sizeof(demo),"corleon_%s_%d",run,mapIndex);
    ServerCommand("tv_record %s",demo); ServerExecute(); recording=true;
    CaptureBegin();
    ChangePhase("Restarting"); ServerCommand("mp_restartgame 1"); ServerExecute(); return Plugin_Handled;
}
public Action Pause(int args) {
    if(StrEqual(phase,"Live")) { SDKCall(setPaused,true); if(SDKCall(isPaused))ChangePhase("Paused");else PrintToServer("CM_ERROR Engine did not pause"); } return Plugin_Handled;
}
public Action Resume(int args) {
    if(StrEqual(phase,"Paused")) { SDKCall(setPaused,false); if(!SDKCall(isPaused))ChangePhase("Live");else PrintToServer("CM_ERROR Engine did not resume"); } return Plugin_Handled;
}
public Action Stop(int args) {
    if(StrEqual(phase,"Paused")) SDKCall(setPaused,false);
    if(recording) { ServerCommand("tv_stoprecord"); ServerExecute(); recording=false; }
    CaptureClose("interrupted");
    ChangePhase("Stopped"); return Plugin_Handled;
}
public void RoundStart(Event event,const char[] name,bool dontBroadcast) {
    roundSerial++;
    if(StrEqual(phase,"Restarting")) ChangePhase("Live");
    if(captureOpen) { if(StrEqual(phase,"Live"))captureRound=alpha+bravo+1; CaptureRow("round_start", ""); }
    if(switchPending) { halftimeComplete=false;switchPending=false; CS_SetTeamScore(3,bravo); CS_SetTeamScore(2,alpha); SetTeamScore(3,bravo);SetTeamScore(2,alpha); for(int i=1;i<=MaxClients;i++) if(IsClientInGame(i)&&slots[i]>=0) { CS_SwitchTeam(i,Side(slots[i])); CS_RespawnPlayer(i); SetEntProp(i,Prop_Send,"m_iAccount",cfg.GetNum("startMoney"));SetEntProp(i,Prop_Send,"m_ArmorValue",0);SetEntProp(i,Prop_Send,"m_bHasHelmet",0);for(int slot=0;slot<5;slot++){int weapon;while((weapon=GetPlayerWeaponSlot(i,slot))!=-1){RemovePlayerItem(i,weapon);AcceptEntityInput(weapon,"Kill");}}GivePlayerItem(i,"weapon_knife");GivePlayerItem(i,Side(slots[i])==3?"weapon_usp":"weapon_glock"); } int switched=0;for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&GetClientTeam(i)==Side(slots[i]))switched++;halftimeComplete=switched==count; }
}
public void RoundEnd(Event event,const char[] name,bool dontBroadcast) {
    if(!StrEqual(phase,"Live")) return;
    int winner=event.GetInt("winner"); if(winner!=2&&winner!=3) return;
    bool firstHalf=alpha+bravo<switchAfter;
    if((winner==3)==firstHalf)alpha++;else bravo++;
    CaptureRow("round_end", "");
    seq++; LogToGame("CORLEON_ROUND run=%s map=%d seq=%d alpha=%d bravo=%d",run,mapIndex,seq,alpha,bravo);
    if(alpha+bravo==switchAfter) switchPending=true;
    if(alpha+bravo>=rounds) {
        SDKCall(setPaused,true);
        ChangePhase("Finalizing");
        ConVar delay=FindConVar("tv_delay");
        float drain=2.0;
        if(delay!=null && delay.FloatValue>0.0) drain+=delay.FloatValue;
        CreateTimer(drain,FinalizeRecording,_,TIMER_FLAG_NO_MAPCHANGE);
    }
}
public Action FinalizeRecording(Handle timer) {
    if(!loaded||!StrEqual(phase,"Finalizing"))return Plugin_Stop;
    if(recording) { ServerCommand("tv_stoprecord"); ServerExecute(); recording=false; }
    CaptureClose("complete");
    SDKCall(setPaused,true);
    ChangePhase("MapComplete");
    return Plugin_Stop;
}
int FindSpectatorTarget() {
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&!IsClientSourceTV(i)&&slots[i]>=0&&GetClientTeam(i)>1&&IsPlayerAlive(i))return i;
    return 0;
}
void EnsureSpectatorCamera(int client) {
    if(!IsClientInGame(client)||IsFakeClient(client)||GetClientTeam(client)!=1)return;
    int target=GetEntPropEnt(client,Prop_Send,"m_hObserverTarget");
    bool valid=target>0&&target<=MaxClients&&IsClientInGame(target)&&!IsClientSourceTV(target)&&slots[target]>=0&&GetClientTeam(target)>1&&IsPlayerAlive(target);
    int mode=GetEntProp(client,Prop_Send,"m_iObserverMode");
    if(valid&&mode!=0)return;
    target=FindSpectatorTarget();
    if(target<=0)return;
    SetEntProp(client,Prop_Send,"m_iObserverMode",5);
    SetEntPropEnt(client,Prop_Send,"m_hObserverTarget",target);
}
void EnsureSpectators() { for(int i=1;i<=MaxClients;i++)EnsureSpectatorCamera(i); }
public Action CS_OnTerminateRound(float &delay,CSRoundEndReason &reason) {
    // The engine must finish its native Game Commencing transition even during warmup.
    if(reason==CSRoundEnd_GameStart) { gameCommenced=true;return Plugin_Continue; }
    if(StrEqual(phase,"Live") && alpha+bravo==rounds-1) {
        ConVar tvDelay=FindConVar("tv_delay");
        float safeDelay=5.0+(tvDelay==null?0.0:tvDelay.FloatValue);
        if(delay<safeDelay)delay=safeDelay;
    }
    if(StrEqual(phase,"Warmup")||StrEqual(phase,"Finalizing")||StrEqual(phase,"MapComplete"))return Plugin_Handled;
    return Plugin_Continue;
}
void Admit(int client) {
    if(!loaded||IsClientSourceTV(client))return;
    if(!IsFakeClient(client)) {
        // The account native checks Steam validation and works on builds that cannot render SteamID64.
        int account = GetSteamAccountID(client, true);
        // Pending/unvalidated identities may observe, but must never match a roster
        // entry (zero also represents an unusable configured account).
        slots[client]=-1;for(int s=0;s<count;s++)if(account!=0 && !bots[s] && steamAccounts[s] == account) { slots[client]=s;break; }
    }
    if(slots[client]>=0)for(int other=1;other<=MaxClients;other++)if(other!=client&&IsClientInGame(other)&&slots[other]==slots[client]) { slots[client]=-1;break; }
    if(slots[client]<0) { if(GetClientTeam(client)!=1)ChangeClientTeam(client,1); return; }
    if(GetClientTeam(client)!=Side(slots[client]))CS_SwitchTeam(client,Side(slots[client]));
    if(IsFakeClient(client))SetClientName(client,names[slots[client]]);
    if(StrEqual(phase,"Warmup")&&!IsPlayerAlive(client))CreateTimer(0.2,Respawn,GetClientUserId(client));
    LogToGame("CORLEON_ID run=%s app=%s userid=%d bot=%d team=%d",run,rosterId[slots[client]],GetClientUserId(client),IsFakeClient(client),GetClientTeam(client));
    CaptureIdentity(client);
}
public void OnClientPutInServer(int client) {
    slots[client]=-1; SDKHook(client,SDKHook_WeaponCanUse,CanUse);
    if (!IsFakeClient(client)) waitForHuman = false;
    if(IsFakeClient(client)&&!IsClientSourceTV(client)&&loaded) {
        if(pending<0) { KickClient(client,"Unassigned tournament bot");return; }
        slots[client]=pending; pending=-1;
    }
    Admit(client);
}
public void OnClientAuthorized(int client,const char[] auth) { if(IsClientInGame(client))Admit(client); }
public void OnClientPostAdminCheck(int client) { Admit(client); }
public void OnClientDisconnect(int client) {
    if(captureOpen)CaptureIdentity(client);
    slots[client] = -1;
    if (!loaded || IsFakeClient(client)) return;
    for (int other = 1; other <= MaxClients; other++)
        if (other != client && IsClientConnected(other) && !IsFakeClient(other)) return;

    // CS:S removes bots when the last human leaves. Clear the quota before it tries to replace them.
    waitForHuman = true;
    pending = -1;
    IntCvar("bot_quota", 0);
}
public Action ClientPause(int client,const char[] command,int argc) { return loaded&&client>0?Plugin_Handled:Plugin_Continue; }
public Action Join(int client,const char[] command,int argc) { if(loaded&&client>0) { Admit(client);return Plugin_Handled; } return Plugin_Continue; }
public void Death(Event event,const char[] name,bool dontBroadcast) { if(StrEqual(phase,"Warmup"))CreateTimer(gameCommenced?0.2:4.0,Respawn,event.GetInt("userid")); }
public Action Respawn(Handle timer,any userid) { int client=GetClientOfUserId(userid);if(client>0&&IsClientInGame(client)&&GetClientTeam(client)>1&&!IsPlayerAlive(client)&&StrEqual(phase,"Warmup"))CS_RespawnPlayer(client);return Plugin_Stop; }
public void Spawn(Event event,const char[] name,bool dontBroadcast) {
    int client=GetClientOfUserId(event.GetInt("userid"));if(client<=0||!IsPlayerAlive(client)||!StrEqual(phase,"Warmup"))return;
    SetEntProp(client,Prop_Send,"m_iAccount",16000);
    for(int slot=0;slot<5;slot++) { int weapon;while((weapon=GetPlayerWeaponSlot(client,slot))!=-1) { RemovePlayerItem(client,weapon);AcceptEntityInput(weapon,"Kill"); } }
    GivePlayerItem(client,"weapon_knife");char weapons[32][32];int n=ExplodeString(allowed,",",weapons,32,32);
    if(n>0) { char weapon[40];Format(weapon,sizeof(weapon),"weapon_%s",weapons[GetRandomInt(0,n-1)]);GivePlayerItem(client,weapon); }
}
bool Listed(const char[] csv,const char[] weapon) { char list[550],entry[64];Format(list,sizeof(list),",%s,",csv);Format(entry,sizeof(entry),",%s,",weapon);return StrContains(list,entry)!=-1; }
public Action CS_OnBuyCommand(int client,const char[] weapon) { if(!loaded)return Plugin_Continue;if(Listed(banned,weapon)|| (StrEqual(phase,"Warmup")&&!Listed(allowed,weapon)))return Plugin_Handled;return Plugin_Continue; }
public Action CanUse(int client,int weapon) { if(!loaded)return Plugin_Continue;char name[64];GetEntityClassname(weapon,name,sizeof(name));ReplaceString(name,sizeof(name),"weapon_","");if(Listed(banned,name)||(StrEqual(phase,"Warmup")&&!StrEqual(name,"knife")&&!Listed(allowed,name)))return Plugin_Handled;return Plugin_Continue; }
public Action Tick(Handle timer) {
    if(!loaded || waitForHuman)return Plugin_Continue;
    if(pending>=0) { if(++pendingTicks<10)return Plugin_Continue;pending=-1; }
    for(int s=0;s<count;s++)if(bots[s]) { bool present=false;for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]==s)present=true;
        if(!present) { pending=s;pendingTicks=0;ServerCommand(Side(s)==3?"bot_add_ct":"bot_add_t");ServerExecute();break; } }
    if(StrEqual(phase,"Warmup"))for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&GetClientTeam(i)>1)SetEntProp(i,Prop_Send,"m_iAccount",16000);
    EnsureSpectators();
    return Plugin_Continue;
}

// Versioned raw evidence. Candidate correlations are never certified shot associations.
void CaptureHooks() {
    char events[][]={"weapon_fire","player_hurt","bullet_impact","weapon_reload","player_death","player_spawn","player_disconnect","player_team","hegrenade_detonate","flashbang_detonate","player_blind","smokegrenade_detonate","bomb_planted","bomb_defused","bomb_exploded"};
    for(int i=0;i<sizeof(events);i++) HookEventEx(events[i],CaptureEvent,EventHookMode_Post);
}
void CaptureRow(const char[] kind,const char[] details) {
    if(!captureOpen)return;
    captureSequence++;
    LogToGame("CMCAP v=1 run=%s map=%d session=%d seq=%d tick=%d kind=%s round=%d phase=%s alpha=%d bravo=%d %s",run,mapIndex,captureSession,captureSequence,GetGameTickCount(),kind,captureRound,phase,alpha,bravo,details);
}
void CaptureBegin() {
    captureSession=GetURandomInt();captureSequence=0;captureRound=0;captureOpen=true;
    for(int i=1;i<=MaxClients;i++){lastFire[i]=0;lastFireTick[i]=-1;}
    CaptureRow("begin","accuracy=Unsupported");
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0)CaptureIdentity(i);
}
void CaptureIdentity(int client) {
    if(!captureOpen||slots[client]<0)return;
    char text[256];
    Format(text,sizeof(text),"uid=%d slot=%d serial=%d player=%s team=%d bot=%d",GetClientUserId(client),client,GetClientSerial(client),rosterId[slots[client]],GetClientTeam(client),IsFakeClient(client));
    CaptureRow("identity",text);
}
void CaptureClose(const char[] outcome) {
    if(!captureOpen)return;
    char text[64];Format(text,sizeof(text),"outcome=%s events=%d",outcome,captureSequence+1);
    CaptureRow("end",text);captureOpen=false;
}
public void OnPluginEnd() { CaptureClose("plugin_unload"); }
public void OnMapEnd() { CaptureClose("map_change"); }
public void CaptureEvent(Event event,const char[] name,bool dontBroadcast) {
    if(!captureOpen)return;
    int uid=event.GetInt("userid"), attacker=event.GetInt("attacker");
    int client=GetClientOfUserId(uid), owner=GetClientOfUserId(attacker);
    if(StrEqual(name,"player_spawn")&&client>0)CaptureIdentity(client);
    char weapon[64],text[512];event.GetString("weapon",weapon,sizeof(weapon));
    // Weapon aliases originate from engine events; retain only a token-safe value.
    for(int i=0;i<strlen(weapon);i++)if(!IsCharAlpha(weapon[i])&&!IsCharNumeric(weapon[i])&&weapon[i]!='_')weapon[i]='_';
    int candidate=0;
    if(StrEqual(name,"weapon_fire")&&client>0){lastFire[client]=captureSequence+1;lastFireTick[client]=GetGameTickCount();}
    if(owner>0 && lastFireTick[owner]==GetGameTickCount())candidate=lastFire[owner];
    Format(text,sizeof(text),"uid=%d serial=%d team=%d",uid,client>0?GetClientSerial(client):0,client>0?GetClientTeam(client):0);
    char extra[384];extra[0]=0;
    if(StrEqual(name,"weapon_fire")||StrEqual(name,"weapon_reload"))Format(extra,sizeof(extra)," weapon=%s",weapon);
    else if(StrEqual(name,"player_hurt"))Format(extra,sizeof(extra)," attacker=%d attackerSerial=%d attackerTeam=%d weapon=%s damage=%d armorDamage=%d health=%d armor=%d hitgroup=%d candidate=%d",attacker,owner>0?GetClientSerial(owner):0,owner>0?GetClientTeam(owner):0,weapon,event.GetInt("dmg_health"),event.GetInt("dmg_armor"),event.GetInt("health"),event.GetInt("armor"),event.GetInt("hitgroup"),candidate);
    else if(StrEqual(name,"player_death"))Format(extra,sizeof(extra)," attacker=%d attackerSerial=%d attackerTeam=%d weapon=%s headshot=%d",attacker,owner>0?GetClientSerial(owner):0,owner>0?GetClientTeam(owner):0,weapon,event.GetBool("headshot"));
    else if(StrEqual(name,"bullet_impact")||StrEqual(name,"hegrenade_detonate")||StrEqual(name,"flashbang_detonate")||StrEqual(name,"smokegrenade_detonate"))Format(extra,sizeof(extra)," x=%.5f y=%.5f z=%.5f",event.GetFloat("x"),event.GetFloat("y"),event.GetFloat("z"));
    else if(StrEqual(name,"player_team"))Format(extra,sizeof(extra)," newTeam=%d oldTeam=%d",event.GetInt("team"),event.GetInt("oldteam"));
    StrCat(text,sizeof(text),extra);
    CaptureRow(name,text);
}
