#pragma semicolon 1
#pragma newdecls required
#include <sourcemod>
#include <sdktools>
#include <sdkhooks>
#include <cstrike>
#undef REQUIRE_EXTENSIONS
#include <dhooks>
#include "game_link_hash.inc"
public Plugin myinfo = { name="CorleonMatch Operations", author="CorleonMatch", description="CS:S tournament control and evidence", version="1.3.25" };
#define SOURCE_PLAYER_NAME_SIZE 32
Handle setPaused,isPaused,tickInterval,maxClients,isDedicated;
KeyValues cfg;
char run[40], phase[24]="Idle", rosterId[32][128], names[32][80], allowed[512], banned[512];
bool waitForHuman;
bool standalone, deathmatch;
bool standaloneStartPrimed;
float deathmatchRemaining, deathmatchStarted;
Handle deathmatchTimer;
int configuredMapSerial;
bool sessionPlayed[32];
int sessionKills[32], sessionDeaths[32];
bool resettingBotRoster;
bool botQuotaSuspended;
bool applyingRosterName[MAXPLAYERS+1];
int teams[32], steamAccounts[32], slots[MAXPLAYERS+1], count, pending=-1, pendingTicks, seq, mapIndex, alpha, bravo, rounds, switchAfter;
bool bots[32], loaded, recording, switchPending, gameCommenced;
#include "warmup-spawns.inc"
bool absent[32], requestedAbsent[32];
int botDifficulties[32];
static const char botDifficultyNames[][] = { "easy", "normal", "hard", "expert" };
int captureSession, captureSequence, captureRound, lastFire[MAXPLAYERS+1], lastFireTick[MAXPLAYERS+1];
bool captureOpen;
bool captureRoundActive;
bool roundParticipated[32];
bool flashHookReady, purchaseCaptureComplete;
DynamicDetour purchaseHook;
int purchaseDepth[MAXPLAYERS+1], purchaseBalance[MAXPLAYERS+1], purchaseSerial[MAXPLAYERS+1];
char purchaseItem[MAXPLAYERS+1][64];
bool purchaseItemAmbiguous[MAXPLAYERS+1];
int roundSerial;
bool halftimeComplete;
int finalizationGeneration, finalizationTick, finalizationDrainTicks, finalizationChecks;
int lockedSerial[MAXPLAYERS+1];
MoveType lockedMoveType[MAXPLAYERS+1];
float lockedNextAttack[MAXPLAYERS+1];
bool spectatorEntry[MAXPLAYERS+1], enteringSpectator[MAXPLAYERS+1];
bool enteringRoster[MAXPLAYERS+1];
bool linkRequested[MAXPLAYERS+1], linkOffered[MAXPLAYERS+1];
char linkProof[MAXPLAYERS+1][65];
float nextLinkAttempt[MAXPLAYERS+1];
float linkQueuedAt[MAXPLAYERS+1];
int observerButtons[MAXPLAYERS+1];
int warmupSpawnTeam[MAXPLAYERS+1];
public void OnPluginStart() {
    char hashCheck[65];GameLinkHash("abc",hashCheck);
    if(!StrEqual(hashCheck,"ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"))SetFailState("Game linking hash self-test failed");
    GameLinkHash("0123456789abcdef01234567",hashCheck);
    if(!StrEqual(hashCheck,"8865fea8edb697169ac2b4f5e6339e16439381033640eeb4f55edbad9bdc2d3d"))SetFailState("Game linking code self-test failed");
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
    RegServerCmd("cm_map_serial", MapSerial);
    RegServerCmd("cm_finish", FinishDeathmatch); RegServerCmd("cm_scores", SessionScores);
    RegServerCmd("cm_reset", ResetStandalone);
    RegServerCmd("cm_warmup",Warmup); RegServerCmd("cm_start",Start); RegServerCmd("cm_pause",Pause); RegServerCmd("cm_resume",Resume); RegServerCmd("cm_stop",Stop);
    RegServerCmd("cm_attendance",Attendance);
    RegServerCmd("cm_linkpanel",LinkPanel); RegServerCmd("cm_bind_identity",BindIdentity);
    RegConsoleCmd("sm_link",RequestLink);
    RegServerCmd("cm_link_result",LinkResult);
    HookEvent("round_start",RoundStart); HookEvent("round_end",RoundEnd); HookEvent("player_death",Death); HookEvent("player_spawn",Spawn);
    HookEvent("player_team",ReadinessTeamChanged);
    CaptureHooks();
    InstallPurchaseObserver();
    AddCommandListener(Join,"jointeam");AddCommandListener(JoinGame,"joingame");
    AddCommandListener(CycleObserver,"spec_next");AddCommandListener(CycleObserver,"spec_prev");
    AddCommandListener(ClientPause,"pause");AddCommandListener(ClientPause,"setpause");AddCommandListener(ClientPause,"unpause");
    CreateTimer(1.0,Tick,_,TIMER_REPEAT);
    for(int i=1;i<=MaxClients;i++) { slots[i]=-1; if(IsClientInGame(i)) HookPlayer(i); }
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
// Preserve the remaining live time across pauses. Only the initial restart resets the limit.
void ChangePhase(const char[] value) {
    if (deathmatch && StrEqual(phase, "Live"))
    {
        deathmatchRemaining -= GetGameTime() - deathmatchStarted;
        delete deathmatchTimer;
    }
    if (deathmatch && StrEqual(value, "Live"))
    {
        deathmatchStarted = GetGameTime();
        deathmatchTimer = CreateTimer(deathmatchRemaining > 0.1 ? deathmatchRemaining : 0.1, DeathmatchExpired, _, TIMER_FLAG_NO_MAPCHANGE);
    }
    strcopy(phase,sizeof(phase),value); seq++; LogToGame("CORLEON run=%s map=%d seq=%d phase=%s alpha=%d bravo=%d",run,mapIndex,seq,phase,alpha,bravo); }
int Side(int slot) { return alpha+bravo>=switchAfter ? (teams[slot]==3?2:3) : teams[slot]; }
public void OnMapStart() { deathmatchTimer = null; ResetWarmupNavigation();warmupPointCount=0;warmupPointAttempts=0;ClearSpawnProtection();roundSerial=0;halftimeComplete=false; gameCommenced=false;loaded=false; recording=false; pending=-1; waitForHuman=false; botQuotaSuspended=false; strcopy(phase,sizeof(phase),"Idle"); for(int i=1;i<=MaxClients;i++) { slots[i]=-1;warmupSpawnTeam[i]=0;spectatorEntry[i]=false;observerButtons[i]=0;lockedSerial[i]=0;linkRequested[i]=false;linkOffered[i]=false; } }
public void OnConfigsExecuted() {
    configuredMapSerial++;
}
public Action MapSerial(int args) {
    PrintToServer("CM_MAP_SERIAL %d", configuredMapSerial);
    return Plugin_Handled;
}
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
    ReleaseFinalPlayers();
    char kind[24];
    cfg.GetString("kind", kind, sizeof(kind), "Tournament");
    standalone = StrEqual(kind, "Casual") || StrEqual(kind, "Deathmatch");
    deathmatch = StrEqual(kind, "Deathmatch");
    standaloneStartPrimed=false;
    if (deathmatch)
    {
        int minutes = cfg.GetNum("deathmatchMinutes", 5);
        if (minutes < 1 || minutes > 60)
        {
            PrintToServer("CM_ERROR Invalid Deathmatch duration");
            return Plugin_Handled;
        }
        deathmatchRemaining = float(minutes * 60);
    }
    ConVar dmEnabled = FindConVar("cssdm_enabled");
    if (deathmatch && (dmEnabled == null || FindConVar("cssdm_force_mapchanges") == null ||
        FindConVar("cssdm_enable_equipment") == null || FindConVar("cssdm_spawn_protection") == null))
    {
        PrintToServer("CM_ERROR CSS:DM did not load on this server installation");
        return Plugin_Handled;
    }
    if (dmEnabled != null) dmEnabled.BoolValue = false;
    for (int i = 0; i < 32; i++)
    {
        sessionPlayed[i] = false;
        sessionKills[i] = 0;
        sessionDeaths[i] = 0;
    }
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
        teams[count]=cfg.GetNum("team"); bots[count]=cfg.GetNum("bot")!=0;
        absent[count]=cfg.GetNum("absent")!=0;
        requestedAbsent[count]=absent[count];
        botDifficulties[count]=cfg.GetNum("difficulty",1);
        if(bots[count] && (botDifficulties[count]<0 || botDifficulties[count]>3)) {
            PrintToServer("CM_ERROR invalid bot difficulty");return Plugin_Handled;
        }
        count++;
    } while(cfg.GotoNextKey()); }
    cfg.Rewind(); loaded=true; recording=false;switchPending=false; pending=-1; botQuotaSuspended=false;
    IntCvar("mp_forcecamera",1); IntCvar("mp_fadetoblack",0); IntCvar("mp_allowspectators",1);
    resettingBotRoster=true;
    IntCvar("mp_autoteambalance",0); IntCvar("mp_limitteams",0); IntCvar("bot_quota",0); IntCvar("bot_auto_vacate",0); IntCvar("bot_join_after_player",0);
    IntCvar("mp_ignore_round_win_conditions",0);
    ConVar quota=FindConVar("bot_quota_mode"); if(quota!=null)quota.SetString("normal");
    ServerCommand("bot_kick"); ServerExecute();
    for(int i=1;i<=MaxClients;i++) { slots[i]=-1;warmupSpawnTeam[i]=0; if(IsClientInGame(i)&&!IsFakeClient(i)) Admit(i); }
    resettingBotRoster=false;
    ChangePhase("Prepared"); return Plugin_Handled;
}
public Action Status(int args) {
    char map[128]; GetCurrentMap(map,sizeof(map));
    int tick=GetGameTickCount(),players=0,absenceCount=0;
    for(int s=0;s<count;s++)if(absent[s]||requestedAbsent[s])absenceCount++;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&GetClientTeam(i)>1)players++;
    PrintToServer("CM_STATE {\"runId\":\"%s\",\"phase\":\"%s\",\"mapIndex\":%d,\"sequence\":%d,\"alpha\":%d,\"bravo\":%d,\"map\":\"%s\",\"recording\":%s,\"engineTime\":%.3f,\"paused\":%s,\"snapshotTick\":%d,\"roundSerial\":%d,\"playerCount\":%d,\"halftimeComplete\":%s,\"absenceCount\":%d}",run,phase,mapIndex,seq,alpha,bravo,map,recording?"true":"false",GetGameTime(),loaded&&SDKCall(isPaused)?"true":"false",tick,roundSerial,players,halftimeComplete?"true":"false",absenceCount);
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&GetClientTeam(i)>1)
        PrintToServer("CM_PLAYER_STATE {\"runId\":\"%s\",\"mapIndex\":%d,\"snapshotTick\":%d,\"roundSerial\":%d,\"playerId\":\"%s\",\"userId\":%d,\"serial\":%d,\"team\":%d,\"alive\":%s,\"ready\":%s}",run,mapIndex,tick,roundSerial,rosterId[slots[i]],GetClientUserId(i),GetClientSerial(i),GetClientTeam(i),IsPlayerAlive(i)?"true":"false",WarmupReady(i)?"true":"false");
    for(int s=0;s<count;s++)if(absent[s]||requestedAbsent[s])
        PrintToServer("CM_ABSENCE {\"playerId\":\"%s\",\"absent\":%s,\"requestedAbsent\":%s}",rosterId[s],absent[s]?"true":"false",requestedAbsent[s]?"true":"false");
    for(int i=1;i<=MaxClients;i++)if(linkRequested[i]&&CanOfferLink(i)) {
        if(GetEngineTime()-linkQueuedAt[i]>30.0) {
            linkRequested[i]=false;linkProof[i][0]='\0';
            PrintToChat(i,"[CorleonMatch] Linking timed out. Please try !link CODE again.");
        } else PrintToServer("CM_LINK_REQUEST {\"serial\":%d,\"account\":%d,\"proof\":\"%s\"}",GetClientSerial(i),GetSteamAccountID(i,true),linkProof[i]);
    }
    return Plugin_Handled;
}
void ApplyAttendance() {
    bool changed=false;
    for(int s=0;s<count;s++) {
        if(absent[s]==requestedAbsent[s])continue;
        absent[s]=requestedAbsent[s];
        changed=true;
        if(absent[s]) {
            if(pending==s)pending=-1;
            for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]==s) {
                warmupSpawnTeam[i]=0;
                slots[i]=-1;
                if(IsFakeClient(i))KickClient(i,"Temporarily absent");
                else EnterSpectator(i);
            }
        }
    }
    if(changed)for(int i=1;i<=MaxClients;i++)
        if(IsClientInGame(i)&&!IsFakeClient(i)&&slots[i]<0)Admit(i);
    if(changed)SyncBotQuota();
}
void SyncBotQuota() {
    // bot_add raises the engine quota. A later KickClient does not lower it,
    // so the engine otherwise refills excluded slots outside our admission path.
    if(resettingBotRoster||botQuotaSuspended)return;
    if(waitForHuman) { IntCvar("bot_quota",0);return; }
    int quota=pending>=0?1:0;
    for(int i=1;i<=MaxClients;i++)
        if(IsClientConnected(i)&&IsFakeClient(i)&&!IsClientSourceTV(i)&&slots[i]>=0&&!absent[slots[i]])quota++;
    IntCvar("bot_quota",quota);
}
public Action Attendance(int args) {
    if(!loaded||args!=2||!(StrEqual(phase,"Warmup")||StrEqual(phase,"Live")||StrEqual(phase,"Paused"))) {
        PrintToServer("CM_ERROR Attendance changes require warmup or an active map");return Plugin_Handled;
    }
    char id[128],value[8];GetCmdArg(1,id,sizeof(id));GetCmdArg(2,value,sizeof(value));
    if(!StrEqual(value,"0")&&!StrEqual(value,"1")) { PrintToServer("CM_ERROR Invalid attendance value");return Plugin_Handled; }
    for(int s=0;s<count;s++)if(StrEqual(rosterId[s],id)) {
        bool exclude=StrEqual(value,"1");
        if(exclude) {
            bool teammate=false;
            for(int other=0;other<count;other++)
                if(other!=s&&teams[other]==teams[s]&&!requestedAbsent[other])teammate=true;
            if(!teammate) { PrintToServer("CM_ERROR Each team must retain a playing member");return Plugin_Handled; }
        }
        requestedAbsent[s]=exclude;
        if(StrEqual(phase,"Warmup"))ApplyAttendance();
        return Plugin_Handled;
    }
    PrintToServer("CM_ERROR Unknown roster player");return Plugin_Handled;
}
public Action Roster(int args) {
    for(int i=1;i<=MaxClients;i++) if(IsClientInGame(i)&&slots[i]>=0)
        PrintToServer("CM_PLAYER {\"playerId\":\"%s\",\"userId\":%d,\"slot\":%d,\"team\":%d,\"bot\":%s,\"requestedDifficulty\":%d}",rosterId[slots[i]],GetClientUserId(i),i,GetClientTeam(i),IsFakeClient(i)?"true":"false",IsFakeClient(i)?botDifficulties[slots[i]]:-1);
    return Plugin_Handled;
}
public Action Warmup(int args) {
    if(!loaded||!StrEqual(phase,"Prepared")||cfg.GetNum("warmupEnabled",1)==0) return Plugin_Handled;
    for(int i=1;i<=MaxClients;i++)warmupSpawnTeam[i]=0;
    ClearSpawnProtection();if(cfg.GetNum("warmupCombat",1)!=0)SeedWarmupPoints();
    if(recording) { ServerCommand("tv_stoprecord"); ServerExecute(); recording=false; }
    IntCvar("mp_friendlyfire",cfg.GetNum("warmupFriendlyFire")); IntCvar("mp_freezetime",0); IntCvar("mp_startmoney",16000);
    // Permit the initial native Game Commencing transition before suppressing wins.
    IntCvar("mp_ignore_round_win_conditions",gameCommenced?1:0);
    CS_SetTeamScore(2,0);CS_SetTeamScore(3,0);SetTeamScore(2,0);SetTeamScore(3,0);
    ChangePhase("Warmup"); ServerCommand("mp_restartgame 1"); ServerExecute(); return Plugin_Handled;
}
public Action Start(int args) {
    if(!loaded||!(standalone ? StrEqual(phase,"Prepared") : StrEqual(phase,"Warmup"))) { PrintToServer("CM_ERROR Start warmup before starting the official match"); return Plugin_Handled; }
    {
        bool sourceTv = false;
        for (int i = 1; i <= MaxClients; i++)
            if (IsClientInGame(i) && IsClientSourceTV(i)) sourceTv = true;
        if (!sourceTv) { PrintToServer("CM_ERROR SourceTV is not connected"); return Plugin_Handled; }
    }
    int alphaPlayers=0,bravoPlayers=0;
    for(int s=0;s<count;s++) { if(absent[s])continue; if(teams[s]==3)alphaPlayers++;else bravoPlayers++;
        if (standalone) continue; // Roster members may join throughout a standalone match.
        bool present=false; for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&!IsClientSourceTV(i)&&slots[i]==s&&WarmupReady(i))present=true;
        if(!present) { PrintToServer("CM_ERROR Every roster player must be connected, on the assigned team and have spawned during this warmup"); return Plugin_Handled; } }
    if((deathmatch&&cfg.GetNum("freeForAll",1)!=0) ? alphaPlayers+bravoPlayers<2 : (alphaPlayers==0||bravoPlayers==0)) { PrintToServer("CM_ERROR Both teams must have a playing roster member");return Plugin_Handled; }
    ClearSpawnProtection();IntCvar("mp_ignore_round_win_conditions",0);
    IntCvar("mp_friendlyfire",cfg.GetNum("friendlyFire")); IntCvar("mp_freezetime",cfg.GetNum("freezeTime"));
    FloatCvar("mp_roundtime",float(cfg.GetNum("roundTime"))/60.0); FloatCvar("mp_buytime",float(cfg.GetNum("buyTime"))/60.0);
    IntCvar("mp_c4timer",cfg.GetNum("bombTime")); IntCvar("mp_startmoney",cfg.GetNum("startMoney"));
    IntCvar("mp_maxrounds",0); IntCvar("mp_winlimit",0); IntCvar("mp_timelimit",0); IntCvar("sv_pausable",1);
    alpha=0;bravo=0; CS_SetTeamScore(2,0); CS_SetTeamScore(3,0);
    char demo[160]; Format(demo,sizeof(demo),"corleon_%s_%d",run,mapIndex);
    ServerCommand("tv_record %s",demo); ServerExecute(); recording=true;
    CaptureBegin();
    if (standalone)
    {
        if (deathmatch)
        {
            IntCvar("cssdm_ffa_enabled",cfg.GetNum("freeForAll",1));
            // Corleon owns collision-checked placement on this actual map variant.
            ConVar spawnMethod=FindConVar("cssdm_spawn_method");
            if(spawnMethod!=null)spawnMethod.SetString("none");
            IntCvar("cssdm_force_mapchanges",0);
            IntCvar("cssdm_bots_balance",0);
            IntCvar("mp_freezetime",0);
        }
        ChangePhase("Restarting");
        ServerCommand("mp_restartgame 1");
        ServerExecute();
        return Plugin_Handled;
    }
    ChangePhase("Restarting"); ServerCommand("mp_restartgame 1"); ServerExecute(); return Plugin_Handled;
}
public Action Pause(int args) {
    if(StrEqual(phase,"Live")) { SDKCall(setPaused,true); if(SDKCall(isPaused))ChangePhase("Paused");else PrintToServer("CM_ERROR Engine did not pause"); } return Plugin_Handled;
}
public Action Resume(int args) {
    if(StrEqual(phase,"Paused")) { SDKCall(setPaused,false); if(!SDKCall(isPaused))ChangePhase("Live");else PrintToServer("CM_ERROR Engine did not resume"); } return Plugin_Handled;
}
public Action Stop(int args) {
    delete deathmatchTimer;
    if (deathmatch) IntCvar("cssdm_enabled",0);
    ClearSpawnProtection();
    // Let the engine remove clients during teardown without rewriting its quota.
    botQuotaSuspended=true;
    IntCvar("mp_ignore_round_win_conditions",0);
    finalizationGeneration++;
    if(SDKCall(isPaused)) SDKCall(setPaused,false);
    if(recording) { ServerCommand("tv_stoprecord"); ServerExecute(); recording=false; }
    CaptureClose("interrupted");
    ChangePhase("Stopped"); ReleaseFinalPlayers(); return Plugin_Handled;
}
public Action ResetStandalone(int args) {
    if(!loaded||!standalone||!StrEqual(phase,"Stopped")) {
        PrintToServer("CM_ERROR Stop the standalone attempt before resetting it");return Plugin_Handled;
    }
    delete deathmatchTimer;
    deathmatchRemaining=deathmatch?float(cfg.GetNum("deathmatchMinutes",5)*60):0.0;
    alpha=0;bravo=0;switchPending=false;halftimeComplete=false;standaloneStartPrimed=false;
    CS_SetTeamScore(2,0);CS_SetTeamScore(3,0);SetTeamScore(2,0);SetTeamScore(3,0);
    for(int s=0;s<count;s++) { sessionPlayed[s]=false;sessionKills[s]=0;sessionDeaths[s]=0; }
    botQuotaSuspended=false;
    ChangePhase("Prepared");
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0) {
        warmupSpawnTeam[i]=0;Admit(i);
    }
    SyncBotQuota();
    return Plugin_Handled;
}
public void RoundStart(Event event,const char[] name,bool dontBroadcast) {
    roundSerial++;
    if(StrEqual(phase,"Warmup")) {
        CS_SetTeamScore(2,0);CS_SetTeamScore(3,0);SetTeamScore(2,0);SetTeamScore(3,0);
    }
    if(StrEqual(phase,"Restarting"))
    {
        if(standalone&&!deathmatch&&!standaloneStartPrimed) {
            PrimeStandaloneStart();
            return;
        }
        if (deathmatch)
        {
            IntCvar("cssdm_enabled",1);
            IntCvar("mp_ignore_round_win_conditions",1);
        }
        ChangePhase("Live");
    }
    if (standalone && StrEqual(phase,"Live"))
        for (int i = 1; i <= MaxClients; i++)
            if (IsClientInGame(i) && IsPlayerAlive(i) && slots[i] >= 0)
                sessionPlayed[slots[i]] = true;
    if(captureOpen) { captureRoundActive=StrEqual(phase,"Live"); if(captureRoundActive)captureRound=alpha+bravo+1; CaptureRow("round_start", ""); }
    for(int s=0;s<count;s++)roundParticipated[s]=false;
    if(switchPending) SwitchHalftime();
    if(captureRoundActive) {
        for(int i=1;i<=MaxClients;i++)
            if(IsClientInGame(i)&&slots[i]>=0&&GetClientTeam(i)==Side(slots[i])&&IsPlayerAlive(i))
                roundParticipated[slots[i]]=true;
    }
}
void PrimeStandaloneStart() {
    if(!standalone||deathmatch||standaloneStartPrimed||!StrEqual(phase,"Restarting"))return;
    int ct=0,t=0;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i)) {
        if(GetClientTeam(i)==3)ct=i;
        if(GetClientTeam(i)==2)t=i;
    }
    if(ct==0||t==0)return;
    // Prime the native first win check during initialization, before any kills
    // or deaths are official. Its Game Commencing reset must precede Live.
    standaloneStartPrimed=true;
    ForcePlayerSuicide(ct);
    ServerCommand("mp_restartgame 1");ServerExecute();
}
void SwitchHalftime() {
    halftimeComplete=false;switchPending=false;
    CS_SetTeamScore(3,bravo);CS_SetTeamScore(2,alpha);SetTeamScore(3,bravo);SetTeamScore(2,alpha);
    // Switch everyone before respawning. Remove the old half's C4 before
    // resetting inventories, then assign it once after every player is ready.
    int bomb=-1;while((bomb=FindEntityByClassname(bomb,"weapon_c4"))!=-1) {
        int owner=GetEntPropEnt(bomb,Prop_Send,"m_hOwnerEntity");
        if(owner>0&&owner<=MaxClients)RemovePlayerItem(owner,bomb);
        AcceptEntityInput(bomb,"Kill");
    }
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0)CS_SwitchTeam(i,Side(slots[i]));
    int carrier=0,switched=0;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0) {
        CS_RespawnPlayer(i);
        SetEntProp(i,Prop_Send,"m_iAccount",cfg.GetNum("startMoney"));
        SetEntProp(i,Prop_Send,"m_ArmorValue",0);SetEntProp(i,Prop_Send,"m_bHasHelmet",0);
        for(int slot=0;slot<5;slot++) { int weapon;while((weapon=GetPlayerWeaponSlot(i,slot))!=-1) { RemovePlayerItem(i,weapon);AcceptEntityInput(weapon,"Kill"); } }
        GivePlayerItem(i,"weapon_knife");GivePlayerItem(i,Side(slots[i])==3?"weapon_usp":"weapon_glock");
        if(GetClientTeam(i)==Side(slots[i])&&IsPlayerAlive(i)) { switched++;if(GetClientTeam(i)==2)carrier=i; }
    }
    // Maps without bomb targets must not acquire an artificial objective.
    if(carrier>0&&FindEntityByClassname(-1,"func_bomb_target")!=-1) {
        int c4=GivePlayerItem(carrier,"weapon_c4");
        if(c4==-1)LogError("Halftime C4 assignment failed for userid %d",GetClientUserId(carrier));
    }
    int required=0;
    for(int s=0;s<count;s++)if(!absent[s])required++;
    halftimeComplete=switched==required;
}
public void RoundEnd(Event event,const char[] name,bool dontBroadcast) {
    if(deathmatch || !StrEqual(phase,"Live") || captureOpen&&!captureRoundActive) return;
    int winner=event.GetInt("winner"); if(winner!=2&&winner!=3) return;
    if(captureRoundActive) {
        for(int s=0;s<count;s++) {
            bool survived=false;
            for(int i=1;i<=MaxClients;i++)
                if(IsClientInGame(i)&&slots[i]==s&&GetClientTeam(i)==Side(s)&&IsPlayerAlive(i))
                    survived=true;
            char attendance[192];
            Format(attendance,sizeof(attendance),"player=%s played=%d survived=%d",rosterId[s],roundParticipated[s]||survived,survived);
            CaptureRow("participation",attendance);
        }
    }
    bool firstHalf=alpha+bravo<switchAfter;
    if((winner==3)==firstHalf)alpha++;else bravo++;
    CaptureRow("round_end", "");
    captureRoundActive=false;
    seq++; LogToGame("CORLEON_ROUND run=%s map=%d seq=%d alpha=%d bravo=%d",run,mapIndex,seq,alpha,bravo);
    if(alpha+bravo==switchAfter) switchPending=true;
    if(alpha+bravo>=rounds) {
        BeginMapFinalization();
    } else ApplyAttendance();
}
void BeginMapFinalization() {
    if (deathmatch) IntCvar("cssdm_enabled",0);
    botQuotaSuspended=true;
    if(SDKCall(isPaused))SDKCall(setPaused,false);
    ChangePhase("Finalizing");
    // Keep simulation/network frames running: pausing here can strand the
    // final death and round_end in SourceTV's delayed frame queue.
    LockFinalPlayers();
    ConVar delay=FindConVar("tv_delay");
    float drain=2.0;
    if(delay!=null && delay.FloatValue>0.0) drain+=delay.FloatValue;
    finalizationTick=GetGameTickCount();
    finalizationDrainTicks=RoundToCeil(drain/GetTickInterval());
    finalizationChecks=0;
    LogToGame("CORLEON_DRAIN run=%s map=%d stage=begin tick=%d requiredTicks=%d",run,mapIndex,finalizationTick,finalizationDrainTicks);
    CreateTimer(drain,FinalizeRecording,++finalizationGeneration,TIMER_FLAG_NO_MAPCHANGE);
}
void CompleteStandaloneMap() {
    if(deathmatch)CaptureRow("session_end", "");
    BeginMapFinalization();
}
public Action DeathmatchExpired(Handle timer)
{
    if (timer != deathmatchTimer) return Plugin_Stop;
    deathmatchTimer = null;
    if (loaded && deathmatch && StrEqual(phase, "Live")) CompleteStandaloneMap();
    return Plugin_Stop;
}

public Action FinishDeathmatch(int args) {
    if (!loaded || !deathmatch || !(StrEqual(phase,"Live") || StrEqual(phase,"Paused"))) {
        PrintToServer("CM_ERROR Only a live or paused Deathmatch can be finished");
        return Plugin_Handled;
    }
    CompleteStandaloneMap();
    return Plugin_Handled;
}
public Action SessionScores(int args) {
    if (!loaded || !standalone || !(StrEqual(phase,"MapComplete") || (deathmatch && StrEqual(phase,"Stopped")))) {
        PrintToServer("CM_ERROR Match scores are not final");
        return Plugin_Handled;
    }
    int rows = 0;
    for (int s = 0; s < count; s++) {
        if (!sessionPlayed[s]) continue;
        PrintToServer("CM_SCORE {\"userId\":\"%s\",\"kills\":%d,\"deaths\":%d}", rosterId[s], sessionKills[s], sessionDeaths[s]);
        rows++;
    }
    PrintToServer("CM_SCORES_END %d", rows);
    return Plugin_Handled;
}
public Action FinalizeRecording(Handle timer,any generation) {
    if(!loaded||!StrEqual(phase,"Finalizing")||generation!=finalizationGeneration)return Plugin_Stop;
    if(SDKCall(isPaused)||GetGameTickCount()-finalizationTick<finalizationDrainTicks) {
        if(++finalizationChecks<8)CreateTimer(0.25,FinalizeRecording,generation,TIMER_FLAG_NO_MAPCHANGE);
        else PrintToServer("CM_ERROR SourceTV drain did not advance enough engine frames; recording retained for reconciliation");
        return Plugin_Stop;
    }
    if(recording) { ServerCommand("tv_stoprecord"); ServerExecute(); recording=false; }
    CaptureClose("complete");
    LogToGame("CORLEON_DRAIN run=%s map=%d stage=complete tick=%d advancedTicks=%d",run,mapIndex,GetGameTickCount(),GetGameTickCount()-finalizationTick);
    SDKCall(setPaused,true);
    ChangePhase("MapComplete");
    return Plugin_Stop;
}
bool FinalCombatLocked() { return loaded&&(StrEqual(phase,"Finalizing")||StrEqual(phase,"MapComplete")); }
void LockFinalPlayer(int client) {
    if(!IsClientInGame(client)||IsClientSourceTV(client)||GetClientTeam(client)<=1||!IsPlayerAlive(client))return;
    if(lockedSerial[client]!=GetClientSerial(client)) {
        lockedSerial[client]=GetClientSerial(client);
        lockedMoveType[client]=GetEntityMoveType(client);
        lockedNextAttack[client]=GetEntPropFloat(client,Prop_Send,"m_flNextAttack");
    }
    SetEntityMoveType(client,MOVETYPE_NONE);
    SetEntPropFloat(client,Prop_Send,"m_flNextAttack",GetGameTime()+3600.0);
}
void LockFinalPlayers() { for(int i=1;i<=MaxClients;i++)LockFinalPlayer(i); }
void ReleaseFinalPlayers() {
    for(int i=1;i<=MaxClients;i++) {
        if(lockedSerial[i]!=0&&IsClientInGame(i)&&lockedSerial[i]==GetClientSerial(i)) {
            SetEntityMoveType(i,lockedMoveType[i]);
            SetEntPropFloat(i,Prop_Send,"m_flNextAttack",lockedNextAttack[i]);
        }
        lockedSerial[i]=0;
    }
}
public Action FinalDamage(int victim,int &attacker,int &inflictor,float &damage,int &damageType) {
    if(!FinalCombatLocked()&&!SpawnProtected(victim)&&
        !(loaded && standalone && (StrEqual(phase,"Prepared") || StrEqual(phase,"Restarting"))))return Plugin_Continue;
    damage=0.0;return Plugin_Handled;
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
    // Roaming is an intentional watcher choice, not a missing chase target.
    if(mode==6||(valid&&(mode==4||mode==5)))return;
    target=FindSpectatorTarget();
    if(target<=0)return;
    SetEntProp(client,Prop_Send,"m_iObserverMode",5);
    SetEntPropEnt(client,Prop_Send,"m_hObserverTarget",target);
}
void EnterSpectator(int client) {
    if(spectatorEntry[client]&&GetClientTeam(client)==1)return;
    // ChangeClientTeam alone can leave CS:S in its welcome/picking-team
    // lifecycle. Let the engine handle joingame/jointeam, not just netprops.
    enteringSpectator[client]=true;
    FakeClientCommand(client,"joingame");
    FakeClientCommand(client,"jointeam 1");
    enteringSpectator[client]=false;
    spectatorEntry[client]=GetClientTeam(client)==1;
}
void EnsureSpectators() {
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&!IsFakeClient(i)&&slots[i]<0) {
        EnterSpectator(i);EnsureSpectatorCamera(i);
    }
}
void HookPlayer(int client) {
    if(IsClientSourceTV(client))return;
    SDKHook(client,SDKHook_WeaponCanUse,CanUse);
    SDKHook(client,SDKHook_WeaponDropPost,WeaponDropped);
    SDKHook(client,SDKHook_PostThinkPost,ObserverThink);
    SDKHook(client,SDKHook_OnTakeDamage,FinalDamage);
}
public void ObserverThink(int client) {
    if(!loaded||IsFakeClient(client)||slots[client]<0||GetClientTeam(client)<2||IsPlayerAlive(client))return;
    // Leave the short death animation alone. Once observing, enforce own-team
    // in-eye even if the client requests chase/free camera or an enemy target.
    if(GetEntProp(client,Prop_Send,"m_iObserverMode")<4)return;
    int target=GetEntPropEnt(client,Prop_Send,"m_hObserverTarget");
    if(!ValidTeammateTarget(client,target))CycleTeammateTarget(client,1);
    if(GetEntProp(client,Prop_Send,"m_iObserverMode")!=4)SetEntProp(client,Prop_Send,"m_iObserverMode",4);
}
bool ValidTeammateTarget(int client,int target) {
    return target>0&&target<=MaxClients&&target!=client&&IsClientInGame(target)&&
        !IsClientSourceTV(target)&&slots[target]>=0&&GetClientTeam(target)==GetClientTeam(client)&&IsPlayerAlive(target);
}
void CycleTeammateTarget(int client,int direction) {
    int current=GetEntPropEnt(client,Prop_Send,"m_hObserverTarget");
    int anchor=current>0&&current<=MaxClients?current:client;
    int target=0;
    for(int step=1;step<=MaxClients;step++) {
        int candidate=((anchor-1+direction*step+MaxClients)%MaxClients)+1;
        if(ValidTeammateTarget(client,candidate)) { target=candidate;break; }
    }
    SetEntPropEnt(client,Prop_Send,"m_hObserverTarget",target>0?target:-1);
    if(GetEntProp(client,Prop_Send,"m_iObserverMode")!=4)SetEntProp(client,Prop_Send,"m_iObserverMode",4);
}
bool RestrictedObserver(int client) {
    return loaded&&client>0&&IsClientInGame(client)&&!IsFakeClient(client)&&slots[client]>=0&&
        GetClientTeam(client)>1&&!IsPlayerAlive(client)&&GetEntProp(client,Prop_Send,"m_iObserverMode")>=4;
}
public Action CycleObserver(int client,const char[] command,int argc) {
    if(!RestrictedObserver(client))return Plugin_Continue;
    CycleTeammateTarget(client,StrEqual(command,"spec_prev")?-1:1);
    return Plugin_Handled;
}
public Action OnPlayerRunCmd(int client,int &buttons,int &impulse,float velocity[3],float angles[3],int &weapon,int &subtype,int &cmdnum,int &tickcount,int &seed,int mouse[2]) {
    ObserveWarmupInput(client,buttons,weapon,velocity);
    if(FinalCombatLocked()&&IsPlayerAlive(client)&&GetClientTeam(client)>1) {
        LockFinalPlayer(client);buttons=0;impulse=0;weapon=0;
        velocity[0]=0.0;velocity[1]=0.0;velocity[2]=0.0;
        return Plugin_Changed;
    }
    if(!RestrictedObserver(client)) { observerButtons[client]=0;return Plugin_Continue; }
    int pressed=buttons&(IN_ATTACK|IN_ATTACK2);
    int newlyPressed=pressed&~observerButtons[client];observerButtons[client]=pressed;
    if(newlyPressed!=0)CycleTeammateTarget(client,(newlyPressed&IN_ATTACK)!=0?1:-1);
    // Handle dead-player target cycling here so the native cycle cannot pick an
    // enemy/invalid slot and then get snapped back by the restriction fallback.
    buttons&=~(IN_ATTACK|IN_ATTACK2);
    return pressed!=0?Plugin_Changed:Plugin_Continue;
}
public void WeaponDropped(int client,int weapon) {
    // CS:S can report -1 for an already removed item during death stripping.
    if(loaded&&StrEqual(phase,"Warmup")&&weapon>MaxClients&&IsValidEntity(weapon))
        RequestFrame(CleanDroppedWeapon,EntIndexToEntRef(weapon));
}
public void CleanDroppedWeapon(any reference) {
    if(!loaded||!StrEqual(phase,"Warmup"))return;
    int weapon=EntRefToEntIndex(reference);
    if(weapon==INVALID_ENT_REFERENCE||!IsValidEntity(weapon))return;
    char classname[64];GetEntityClassname(weapon,classname,sizeof(classname));
    if(StrEqual(classname,"weapon_c4")||!HasEntProp(weapon,Prop_Send,"m_hOwnerEntity"))return;
    if(GetEntPropEnt(weapon,Prop_Send,"m_hOwnerEntity")<=0)AcceptEntityInput(weapon,"Kill");
}
void CleanWarmupFloor() {
    // Periodic sweep covers death drops and entities created after drop hooks.
    int weapon=-1;
    while((weapon=FindEntityByClassname(weapon,"weapon_*"))!=-1)CleanDroppedWeapon(EntIndexToEntRef(weapon));
}
public Action CS_OnTerminateRound(float &delay,CSRoundEndReason &reason) {
    // The engine must finish its native Game Commencing transition even during warmup.
    if(reason==CSRoundEnd_GameStart) {
        gameCommenced=true;
        if(loaded&&StrEqual(phase,"Warmup"))IntCvar("mp_ignore_round_win_conditions",1);
        return Plugin_Continue;
    }
    if(!standalone && StrEqual(phase,"Live") && alpha+bravo==rounds-1) {
        ConVar tvDelay=FindConVar("tv_delay");
        float safeDelay=5.0+(tvDelay==null?0.0:tvDelay.FloatValue);
        if(delay<safeDelay) {
            delay=safeDelay;
            return Plugin_Changed;
        }
    }
    if(StrEqual(phase,"Warmup")||StrEqual(phase,"Finalizing")||StrEqual(phase,"MapComplete"))return Plugin_Handled;
    return Plugin_Continue;
}
bool LinkingPhase() {
    return StrEqual(phase,"Prepared")||StrEqual(phase,"Warmup")||
        (standalone&&(StrEqual(phase,"Restarting")||StrEqual(phase,"Live")||StrEqual(phase,"Paused")));
}
bool CanOfferLink(int client) {
    if(!loaded||!LinkingPhase()||client<=0||!IsClientInGame(client)||IsFakeClient(client)||slots[client]>=0)return false;
    int account=GetSteamAccountID(client,true);
    if(account==0)return false;
    bool missing=false;
    for(int s=0;s<count;s++)if(!bots[s]) {
        if(steamAccounts[s]==account)return false;
        if(steamAccounts[s]==0)missing=true;
    }
    return missing;
}
void OfferLink(int client) {
    if(!linkRequested[client]&&!linkOffered[client]&&CanOfferLink(client)) {
        linkOffered[client]=true;
        PrintToChat(client,"[CorleonMatch] Get a linking code from your Web profile menu, then type !link CODE in chat.");
    }
}
public Action RequestLink(int client,int args) {
    char code[256];if(args==1)GetCmdArg(1,code,sizeof(code));
    SubmitLinkCode(client,code);
    return Plugin_Handled;
}
// Handle before normal chat broadcasting or game chat logs. Never echo codes.
public Action OnClientSayCommand(int client,const char[] command,const char[] text) {
    if((StrContains(text,"!link",false)==0||StrContains(text,"/link",false)==0)&&(text[5]==' '||text[5]=='\t'||text[5]==':'||text[5]=='\0')) {
        char code[256];strcopy(code,sizeof(code),text[5]);TrimString(code);SubmitLinkCode(client,code);return Plugin_Handled;
    }
    return Plugin_Continue;
}
void SubmitLinkCode(int client,const char[] code) {
    if(!CanOfferLink(client)) { if(client>0)PrintToChat(client,"[CorleonMatch] Account linking is unavailable for this slot or phase.");return; }
    if(strlen(code)!=24) { PrintToChat(client,"[CorleonMatch] Use !link CODE with the code from your Web profile menu.");return; }
    if(GetEngineTime()<nextLinkAttempt[client]||linkRequested[client]) { PrintToChat(client,"[CorleonMatch] Please wait before trying again.");return; }
    char normalized[25];
    for(int i=0;i<24;i++) { int ch=CharToLower(code[i]);if(!((ch>='0'&&ch<='9')||(ch>='a'&&ch<='f'))) { PrintToChat(client,"[CorleonMatch] Invalid code format.");return; }normalized[i]=ch; }
    GameLinkHash(normalized,linkProof[client]);
    nextLinkAttempt[client]=GetEngineTime()+3.0;linkQueuedAt[client]=GetEngineTime();linkRequested[client]=true;
    PrintToChat(client,"[CorleonMatch] Checking your linking code...");
}
public Action LinkResult(int args) {
    if(args!=4)return Plugin_Handled;
    char serial[16],account[16],proof[65],linked[4];GetCmdArg(1,serial,sizeof(serial));GetCmdArg(2,account,sizeof(account));GetCmdArg(3,proof,sizeof(proof));GetCmdArg(4,linked,sizeof(linked));
    int client=GetClientFromSerial(StringToInt(serial));
    if(client<=0||!IsClientInGame(client)||GetSteamAccountID(client,true)!=StringToInt(account)||!linkRequested[client]||!StrEqual(proof,linkProof[client]))return Plugin_Handled;
    linkRequested[client]=false;linkProof[client][0]='\0';
    PrintToChat(client,StrEqual(linked,"1")?"[CorleonMatch] Account linked. Joining your assigned team...":"[CorleonMatch] Code invalid, expired or unavailable for this roster. Check your Web profile and readiness.");
    return Plugin_Handled;
}
public Action LinkPanel(int args) {
    if(args!=3)return Plugin_Handled;
    char serial[16],account[16],url[512];GetCmdArg(1,serial,sizeof(serial));GetCmdArg(2,account,sizeof(account));GetCmdArg(3,url,sizeof(url));
    int client=GetClientFromSerial(StringToInt(serial));
    if(!CanOfferLink(client)||!linkRequested[client]||GetSteamAccountID(client,true)!=StringToInt(account))return Plugin_Handled;
    if(StrEqual(url,"-")) {
        linkRequested[client]=false;linkOffered[client]=true;
        PrintToChat(client,"[CorleonMatch] Linking is unavailable for this account. Ask the tournament operator or try !link again.");
        return Plugin_Handled;
    }
    linkRequested[client]=false;linkOffered[client]=true;
    ShowMOTDPanel(client,"CorleonMatch account linking",url,MOTDPANEL_TYPE_URL);
    PrintToServer("CM_LINK_PANEL %d",GetClientSerial(client));
    return Plugin_Handled;
}
public Action BindIdentity(int args) {
    if(!loaded||args!=2||!LinkingPhase()) { PrintToServer("CM_ERROR Linking is unavailable in this phase");return Plugin_Handled; }
    char id[128],gameId[32];int steamId[2];GetCmdArg(1,id,sizeof(id));GetCmdArg(2,gameId,sizeof(gameId));
    if(strlen(gameId)!=17||StringToInt64(gameId,steamId)!=17||steamId[1]!=0x01100001||steamId[0]==0) { PrintToServer("CM_ERROR Invalid game identity");return Plugin_Handled; }
    int slot=-1;
    for(int s=0;s<count;s++)if(!bots[s]) {
        if(StrEqual(rosterId[s],id))slot=s;
        else if(steamAccounts[s]==steamId[0]) { PrintToServer("CM_ERROR Game identity already assigned");return Plugin_Handled; }
    }
    if(slot<0||(steamAccounts[slot]!=0&&steamAccounts[slot]!=steamId[0])) { PrintToServer("CM_ERROR Frozen game identity cannot change");return Plugin_Handled; }
    steamAccounts[slot]=steamId[0];
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&!IsFakeClient(i)&&GetSteamAccountID(i,true)==steamId[0]) {
        linkRequested[i]=false;linkOffered[i]=true;Admit(i);
    }
    PrintToServer("CM_IDENTITY_BOUND");return Plugin_Handled;
}
void Admit(int client) {
    if(!loaded||IsClientSourceTV(client))return;
    int previousSlot=slots[client];
    if(!IsFakeClient(client)) {
        // The account native checks Steam validation and works on builds that cannot render SteamID64.
        int account = GetSteamAccountID(client, true);
        // Pending/unvalidated identities may observe, but must never match a roster
        // entry (zero also represents an unusable configured account).
        slots[client]=-1;for(int s=0;s<count;s++)if(account!=0 && !bots[s] && !absent[s] && steamAccounts[s] == account) { slots[client]=s;break; }
    }
    if(slots[client]>=0)for(int other=1;other<=MaxClients;other++)if(other!=client&&IsClientInGame(other)&&slots[other]==slots[client]) { slots[client]=-1;break; }
    if(slots[client]!=previousSlot)warmupSpawnTeam[client]=0;
    if(slots[client]<0) { EnterSpectator(client);OfferLink(client); return; }
    spectatorEntry[client]=false;
    if (standalone && !IsFakeClient(client) &&
        (GetClientTeam(client)!=Side(slots[client]) || warmupSpawnTeam[client]==0))
    {
        // CS_SwitchTeam alone leaves a newly connected human in the engine's
        // welcome/class-selection state, which can survive native round restarts.
        enteringRoster[client]=true;
        FakeClientCommand(client,"joingame");
        FakeClientCommand(client,"jointeam %d",Side(slots[client]));
        FakeClientCommand(client,"joinclass 0");
        enteringRoster[client]=false;
    }
    if(GetClientTeam(client)!=Side(slots[client]))CS_SwitchTeam(client,Side(slots[client]));
    if(IsFakeClient(client))SetClientName(client,names[slots[client]]);
    else ApplyRosterName(client);
    if(StrEqual(phase,"Warmup")&&!IsPlayerAlive(client))CreateTimer(0.2,Respawn,GetClientUserId(client));
    if(standalone)CreateTimer(0.2,StandaloneAdmissionSpawn,GetClientUserId(client));
    LogToGame("CORLEON_ID run=%s app=%s userid=%d bot=%d team=%d",run,rosterId[slots[client]],GetClientUserId(client),IsFakeClient(client),GetClientTeam(client));
    CaptureIdentity(client);
}
void ApplyRosterName(int client) {
    int slot = slots[client];
    if (!loaded || slot < 0 || absent[slot] || names[slot][0] == '\0' || applyingRosterName[client]) return;

    char expected[SOURCE_PLAYER_NAME_SIZE], current[MAX_NAME_LENGTH];
    strcopy(expected, sizeof(expected), names[slot]);
    if (!GetClientName(client, current, sizeof(current)) || StrEqual(current, expected)) return;

    applyingRosterName[client] = true;
    SetClientName(client, expected);
    applyingRosterName[client] = false;
}
public void OnClientSettingsChanged(int client) {
    if (loaded && IsClientInGame(client) && !IsFakeClient(client) && slots[client] >= 0 && !applyingRosterName[client])
        RequestFrame(RestoreRosterName, GetClientSerial(client));
}
public void RestoreRosterName(any serial) {
    int client = GetClientFromSerial(serial);
    if (client > 0 && IsClientInGame(client)) ApplyRosterName(client);
}
public void OnClientPutInServer(int client) {
    warmupSpawnTeam[client]=0;
    linkRequested[client]=false;linkOffered[client]=false;
    lockedSerial[client]=0;
    slots[client]=-1;spectatorEntry[client]=false;enteringSpectator[client]=false;observerButtons[client]=0; HookPlayer(client);
    if (!IsFakeClient(client)) waitForHuman = false;
    if(IsFakeClient(client)&&!IsClientSourceTV(client)&&loaded) {
        if(pending<0) { SyncBotQuota();KickClient(client,"Unassigned tournament bot");return; }
        slots[client]=pending; pending=-1;
    }
    Admit(client);
}
public void OnClientAuthorized(int client,const char[] auth) { if(IsClientInGame(client))Admit(client); }
public void OnClientPostAdminCheck(int client) { Admit(client); }
public void OnClientDisconnect(int client) {
    spawnProtectionUntil[client]=0.0;
    warmupSpawnTeam[client]=0;
    linkRequested[client]=false;linkOffered[client]=false;
    lockedSerial[client]=0;
    if(purchaseDepth[client]>0)purchaseCaptureComplete=false;
    purchaseDepth[client]=0;
    if(captureOpen)CaptureIdentity(client);
    slots[client] = -1;
    if (!loaded || botQuotaSuspended) return;
    if(IsFakeClient(client)) { SyncBotQuota();return; }
    for (int other = 1; other <= MaxClients; other++)
        if (other != client && IsClientConnected(other) && !IsFakeClient(other)) return;

    // CS:S removes bots when the last human leaves. Clear the quota before it tries to replace them.
    waitForHuman = true;
    pending = -1;
    IntCvar("bot_quota", 0);
}
public Action ClientPause(int client,const char[] command,int argc) { return loaded&&client>0?Plugin_Handled:Plugin_Continue; }
public Action JoinGame(int client,const char[] command,int argc) {
    if(loaded&&client>0&&!enteringSpectator[client]&&!enteringRoster[client])RequestFrame(CompleteAdmission,GetClientUserId(client));
    return Plugin_Continue;
}
public void CompleteAdmission(any userid) {
    int client=GetClientOfUserId(userid);
    if(!loaded||client<=0||!IsClientInGame(client)||IsFakeClient(client))return;
    // Run after the real welcome/OK command, including on the next map.
    spectatorEntry[client]=false;Admit(client);
}
public Action Join(int client,const char[] command,int argc) {
    if(!loaded||client<=0)return Plugin_Continue;
    if(enteringRoster[client])return Plugin_Continue;
    char requested[8];GetCmdArg(1,requested,sizeof(requested));
    if(enteringSpectator[client]&&slots[client]<0&&StrEqual(requested,"1"))return Plugin_Continue;
    Admit(client);return Plugin_Handled;
}
public void Death(Event event,const char[] name,bool dontBroadcast) {
    int victim = GetClientOfUserId(event.GetInt("userid"));
    if (loaded && standalone && StrEqual(phase,"Live") && victim > 0 && slots[victim] >= 0) {
        sessionPlayed[slots[victim]] = true;
        sessionDeaths[slots[victim]]++;
        int attacker = GetClientOfUserId(event.GetInt("attacker"));
        if (attacker > 0 && attacker != victim && slots[attacker] >= 0 &&
            ((deathmatch&&cfg.GetNum("freeForAll",1)!=0)||GetClientTeam(attacker) != GetClientTeam(victim))) {
            sessionPlayed[slots[attacker]] = true;
            sessionKills[slots[attacker]]++;
        }
    }
    if(PracticeWarmup())CreateTimer(gameCommenced?0.2:4.0,Respawn,event.GetInt("userid"));
}
public Action Respawn(Handle timer,any userid) {
    int client=GetClientOfUserId(userid);
    if(client<=0||!IsClientInGame(client)||!StrEqual(phase,"Warmup")||slots[client]<0||
       absent[slots[client]]||GetClientTeam(client)!=Side(slots[client])||IsPlayerAlive(client))return Plugin_Stop;
    // Deathmatch loops belong only to practice. Admission must still supply the
    // first spawn on the official map, otherwise the readiness gate cannot open.
    if(PracticeWarmup()||!WarmupReady(client))CS_RespawnPlayer(client);
    return Plugin_Stop;
}
public Action StandaloneAdmissionSpawn(Handle timer,any userid) {
    int client=GetClientOfUserId(userid);
    if(!loaded||!standalone||client<=0||!IsClientInGame(client)||slots[client]<0||
       absent[slots[client]]||GetClientTeam(client)!=Side(slots[client])||
       !(StrEqual(phase,"Prepared")||StrEqual(phase,"Restarting")||StrEqual(phase,"Live")))return Plugin_Stop;
    // Supply only the first admission spawn. Ordinary Casual deaths wait for
    // the next round; CSS:DM owns subsequent Deathmatch respawns.
    if(!IsPlayerAlive(client)&&warmupSpawnTeam[client]!=GetClientTeam(client))CS_RespawnPlayer(client);
    return Plugin_Stop;
}
bool WarmupReady(int client) {
    if(!loaded||!StrEqual(phase,"Warmup")||!IsClientInGame(client)||slots[client]<0)return false;
    int slot=slots[client],team=GetClientTeam(client);
    return !absent[slot]&&team==Side(slot)&&warmupSpawnTeam[client]==team;
}
public void ReadinessTeamChanged(Event event,const char[] name,bool dontBroadcast) {
    int client=GetClientOfUserId(event.GetInt("userid"));
    if(client>0&&event.GetInt("team")!=event.GetInt("oldteam"))warmupSpawnTeam[client]=0;
}
public void Spawn(Event event,const char[] name,bool dontBroadcast) {
    int spawned=GetClientOfUserId(event.GetInt("userid"));
    if(spawned>0)spawnProtectionUntil[spawned]=0.0;
    if(loaded&&standalone&&spawned>0&&slots[spawned]>=0&&IsPlayerAlive(spawned)&&
       GetClientTeam(spawned)==Side(slots[spawned]))warmupSpawnTeam[spawned]=GetClientTeam(spawned);
    if (standalone && spawned > 0 && slots[spawned] >= 0 && StrEqual(phase,"Live"))
        sessionPlayed[slots[spawned]] = true;
    if(loaded&&deathmatch&&spawned>0&&slots[spawned]>=0&&cfg.GetNum("randomSpawns",1)!=0)
        RequestFrame(DeathmatchRandomSpawn,GetClientUserId(spawned));
    if(FinalCombatLocked()&&spawned>0) { LockFinalPlayer(spawned);return; }
    if(captureRoundActive&&spawned>0&&slots[spawned]>=0&&GetClientTeam(spawned)==Side(slots[spawned]))
        roundParticipated[slots[spawned]]=true;
    int client=GetClientOfUserId(event.GetInt("userid"));if(client<=0||!IsPlayerAlive(client)||!StrEqual(phase,"Warmup"))return;
    if(slots[client]>=0&&!absent[slots[client]]&&GetClientTeam(client)==Side(slots[client]))warmupSpawnTeam[client]=GetClientTeam(client);
    if(!PracticeWarmup())return;
    RandomWarmupSpawn(client);spawnProtectionUntil[client]=GetGameTime()+5.0;
    SetEntProp(client,Prop_Send,"m_iAccount",16000);
    for(int slot=0;slot<5;slot++) { int weapon;while((weapon=GetPlayerWeaponSlot(client,slot))!=-1) { RemovePlayerItem(client,weapon);AcceptEntityInput(weapon,"Kill"); } }
    GivePlayerItem(client,"weapon_knife");char weapons[32][32];int n=ExplodeString(allowed,",",weapons,32,32);
    if(n>0) { char weapon[40];Format(weapon,sizeof(weapon),"weapon_%s",weapons[GetRandomInt(0,n-1)]);GivePlayerItem(client,weapon); }
}
bool Listed(const char[] csv,const char[] weapon) { char list[550],entry[64];Format(list,sizeof(list),",%s,",csv);Format(entry,sizeof(entry),",%s,",weapon);return StrContains(list,entry)!=-1; }
public Action CS_OnBuyCommand(int client,const char[] weapon) {
    if(!loaded)return Plugin_Continue;
    if(FinalCombatLocked()||Listed(banned,weapon)||(StrEqual(phase,"Warmup")&&!Listed(allowed,weapon)))return Plugin_Handled;
    if(ObservePurchaseFor(client)) {
        if(purchaseDepth[client]==0)purchaseCaptureComplete=false;
        else if(purchaseItem[client][0]==0) {
            strcopy(purchaseItem[client],sizeof(purchaseItem[]),weapon);
            for(int i=0;i<strlen(purchaseItem[client]);i++)if(!IsCharAlpha(purchaseItem[client][i])&&!IsCharNumeric(purchaseItem[client][i])&&purchaseItem[client][i]!='_')purchaseItem[client][i]='_';
        }
        else if(!StrEqual(purchaseItem[client],weapon))purchaseItemAmbiguous[client]=true;
    }
    return Plugin_Continue;
}
public Action CanUse(int client,int weapon) { if(!loaded)return Plugin_Continue;if(FinalCombatLocked())return Plugin_Handled;char name[64];GetEntityClassname(weapon,name,sizeof(name));ReplaceString(name,sizeof(name),"weapon_","");if(Listed(banned,name)||(StrEqual(phase,"Warmup")&&!StrEqual(name,"knife")&&!Listed(allowed,name)))return Plugin_Handled;return Plugin_Continue; }
public Action Tick(Handle timer) {
    if(!loaded||botQuotaSuspended)return Plugin_Continue;
    if(captureOpen&&captureRoundActive&&StrEqual(phase,"Live")&&!SDKCall(isPaused)) {
        for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]>=0&&IsPlayerAlive(i)&&GetClientTeam(i)>1) {
            float origin[3]; GetClientAbsOrigin(i,origin);
            char location[160];
            Format(location,sizeof(location),"uid=%d serial=%d team=%d x=%.5f y=%.5f z=%.5f",GetClientUserId(i),GetClientSerial(i),GetClientTeam(i),origin[0],origin[1],origin[2]);
            CaptureRow("position",location);
        }
    }
    if(PracticeWarmup())CleanWarmupFloor();
    if(PracticeWarmup()||(loaded&&deathmatch&&cfg.GetNum("randomSpawns",1)!=0))ExpandWarmupPoints(128);
    EnsureSpectators();
    if(standalone)for(int i=1;i<=MaxClients;i++)
        if(IsClientInGame(i)&&slots[i]>=0)StandaloneAdmissionSpawn(null,GetClientUserId(i));
    if(standalone&&!deathmatch)PrimeStandaloneStart();
    if(waitForHuman) {
        // A disconnected required human still gates the roster. Explicitly
        // excluding every human permits the remaining bot teams to play.
        bool requiredHuman=false;
        for(int s=0;s<count;s++)if(!bots[s]&&!absent[s])requiredHuman=true;
        if(requiredHuman)return Plugin_Continue;
        waitForHuman=false;
    }
    if(pending>=0) { if(++pendingTicks<10)return Plugin_Continue;pending=-1; }
    SyncBotQuota();
    for(int s=0;s<count;s++)if(bots[s]&&!absent[s]) { bool present=false;for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&slots[i]==s)present=true;
        if(!present) { pending=s;pendingTicks=0;ServerCommand("%s %s",Side(s)==3?"bot_add_ct":"bot_add_t",botDifficultyNames[botDifficulties[s]]);ServerExecute();break; } }
    if(StrEqual(phase,"Warmup"))for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&GetClientTeam(i)>1)SetEntProp(i,Prop_Send,"m_iAccount",16000);
    return Plugin_Continue;
}

// Versioned raw evidence. Candidate correlations are never certified shot associations.
void CaptureHooks() {
    flashHookReady=HookEventEx("weapon_fire",CaptureEvent,EventHookMode_Post);
    char events[][]={"player_hurt","bullet_impact","weapon_reload","player_death","player_spawn","player_disconnect","player_team","hegrenade_detonate","flashbang_detonate","player_blind","smokegrenade_detonate","bomb_planted","bomb_defused","bomb_exploded"};
    for(int i=0;i<sizeof(events);i++) HookEventEx(events[i],CaptureEvent,EventHookMode_Post);
}
void CaptureRow(const char[] kind,const char[] details) {
    if(!captureOpen)return;
    captureSequence++;
    LogToGame("CMCAP v=1 run=%s map=%d session=%d seq=%d tick=%d kind=%s round=%d phase=%s alpha=%d bravo=%d %s",run,mapIndex,captureSession,captureSequence,GetGameTickCount(),kind,captureRound,phase,alpha,bravo,details);
}
void CaptureBegin() {
    captureSession=GetURandomInt();captureSequence=0;captureRound=0;captureOpen=true;captureRoundActive=false;
    purchaseCaptureComplete=purchaseHook!=null;
    for(int i=1;i<=MaxClients;i++){lastFire[i]=0;lastFireTick[i]=-1;purchaseDepth[i]=0;}
    char details[128];
    Format(details,sizeof(details),"accuracy=Unsupported flashThrows=%d purchaseDebits=%d purchaseItems=%d spatial=1 participation=1",flashHookReady,purchaseCaptureComplete,purchaseCaptureComplete);
    CaptureRow("begin",details);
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
    for(int i=1;i<=MaxClients;i++)if(purchaseDepth[i]>0)purchaseCaptureComplete=false;
    char text[160];
    Format(text,sizeof(text),"outcome=%s events=%d flashThrows=%d purchaseDebits=%d purchaseItems=%d spatial=1 participation=1",outcome,captureSequence+1,flashHookReady,purchaseCaptureComplete,purchaseCaptureComplete);
    CaptureRow("end",text);captureOpen=false;
}
public void OnPluginEnd() { CaptureClose("plugin_unload"); }
public void OnMapEnd() { botQuotaSuspended=true;CaptureClose("map_change");ReleaseFinalPlayers(); }

void InstallPurchaseObserver() {
    if(GetFeatureStatus(FeatureType_Native,"DynamicDetour.DynamicDetour")!=FeatureStatus_Available ||
        FindSendPropInfo("CCSPlayer","m_iAccount")<=0)return;
    GameData data=new GameData("sm-cstrike.games");
    if(data==null)return;
    purchaseHook=new DynamicDetour(Address_Null,CallConv_THISCALL,ReturnType_Int,ThisPointer_CBaseEntity);
    bool resolved=purchaseHook!=null&&purchaseHook.SetFromConf(data,SDKConf_Signature,"HandleCommand_Buy_Internal");
    delete data;
    if(resolved) {
        purchaseHook.AddParam(HookParamType_CharPtr);
        if(purchaseHook.Enable(Hook_Pre,PurchaseBefore)&&purchaseHook.Enable(Hook_Post,PurchaseAfter))return;
    }
    delete purchaseHook;
}

bool ObservePurchaseFor(int client) {
    return captureOpen&&purchaseCaptureComplete&&StrEqual(phase,"Live")&&captureRound>0&&
        client>0&&client<=MaxClients&&IsClientInGame(client)&&slots[client]>=0;
}

public MRESReturn PurchaseBefore(int client,DHookReturn result,DHookParam params) {
    if(!ObservePurchaseFor(client))return MRES_Ignored;
    if(purchaseDepth[client]++==0) {
        purchaseBalance[client]=GetEntProp(client,Prop_Send,"m_iAccount");
        purchaseSerial[client]=GetClientSerial(client);
        purchaseItem[client][0]=0;
        purchaseItemAmbiguous[client]=false;
    }
    return MRES_Ignored;
}

public MRESReturn PurchaseAfter(int client,DHookReturn result,DHookParam params) {
    if(client<1||client>MaxClients||purchaseDepth[client]==0||--purchaseDepth[client]>0)return MRES_Ignored;
    if(!ObservePurchaseFor(client)||GetClientSerial(client)!=purchaseSerial[client]) {
        purchaseCaptureComplete=false;
        return MRES_Ignored;
    }
    int before=purchaseBalance[client],after=GetEntProp(client,Prop_Send,"m_iAccount");
    if(before<0||after<0||after>before) {
        purchaseCaptureComplete=false;
        return MRES_Ignored;
    }
    if(purchaseItemAmbiguous[client])purchaseItem[client][0]=0;
    char details[240];
    Format(details,sizeof(details),"uid=%d serial=%d team=%d before=%d after=%d debit=%d result=%d item=%s",
        GetClientUserId(client),purchaseSerial[client],GetClientTeam(client),before,after,before-after,result.Value,purchaseItem[client]);
    CaptureRow("purchase_debit",details);
    return MRES_Ignored;
}

public void OnLibraryRemoved(const char[] name) {
    if(!StrEqual(name,"dhooks"))return;
    purchaseCaptureComplete=false;
    purchaseHook=null;
}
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
    else if(StrEqual(name,"player_death")) {
        Format(extra,sizeof(extra)," attacker=%d attackerSerial=%d attackerTeam=%d weapon=%s headshot=%d",attacker,owner>0?GetClientSerial(owner):0,owner>0?GetClientTeam(owner):0,weapon,event.GetBool("headshot"));
        if(client>0&&owner>0&&IsClientInGame(client)&&IsClientInGame(owner)) {
            float death[3],kill[3];GetClientAbsOrigin(client,death);GetClientAbsOrigin(owner,kill);
            char coords[160];Format(coords,sizeof(coords)," dx=%.5f dy=%.5f dz=%.5f kx=%.5f ky=%.5f kz=%.5f",death[0],death[1],death[2],kill[0],kill[1],kill[2]);
            StrCat(extra,sizeof(extra),coords);
        }
    }
    else if(StrEqual(name,"bullet_impact")||StrEqual(name,"hegrenade_detonate")||StrEqual(name,"flashbang_detonate")||StrEqual(name,"smokegrenade_detonate"))Format(extra,sizeof(extra)," x=%.5f y=%.5f z=%.5f",event.GetFloat("x"),event.GetFloat("y"),event.GetFloat("z"));
    else if(StrEqual(name,"player_team"))Format(extra,sizeof(extra)," newTeam=%d oldTeam=%d",event.GetInt("team"),event.GetInt("oldteam"));
    StrCat(text,sizeof(text),extra);
    CaptureRow(name,text);
}

// Run after CSS:DM and other spawn hooks, using this map's geometry rather than
// presets for a possibly different BSP. Native spawn is retained if no point fits.
public void DeathmatchRandomSpawn(any userid) {
    int client=GetClientOfUserId(userid);
    if(!loaded||!deathmatch||cfg.GetNum("randomSpawns",1)==0||client<=0||
       !IsClientInGame(client)||!IsPlayerAlive(client)||slots[client]<0||
       !(StrEqual(phase,"Live")||StrEqual(phase,"Restarting")||StrEqual(phase,"Prepared")))return;
    RandomWarmupSpawn(client);
}
