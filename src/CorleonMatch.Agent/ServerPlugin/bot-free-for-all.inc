// Native CS:S bots read m_iTeamNum while thinking. Scope opponent perception
// to synchronous virtual AI calls and restore every value before returning.
DynamicHook botFfaUpdateHook, botFfaUpkeepHook;
int botFfaThinkHooks[MAXPLAYERS+1][4];
bool botFfaEnabled;
int botFfaDepth;
int botFfaSavedTeams[32][MAXPLAYERS+1];
int botFfaSavedRefs[32][MAXPLAYERS+1];

bool BotFreeForAllActive() {
    return loaded && botFfaEnabled && (StrEqual(phase,"Warmup") || (deathmatch && StrEqual(phase,"Live")));
}

bool BotFfaPlayer(int client) {
    if(client<1 || client>MaxClients || !IsClientInGame(client) || IsClientSourceTV(client))return false;
    int slot=slots[client];
    if(slot<0 || slot>=count || absent[slot])return false;
    int team=GetEntProp(client,Prop_Send,"m_iTeamNum");
    return team==2 || team==3;
}

// Capture/reporting must retain the real team even during a nested AI call.
int BotFfaRealTeam(int client) {
    int ref=EntIndexToEntRef(client);
    for(int frame=0;frame<botFfaDepth && frame<sizeof(botFfaSavedRefs);frame++)
        if(botFfaSavedRefs[frame][client]==ref)return botFfaSavedTeams[frame][client];
    return GetClientTeam(client);
}

public MRESReturn BotFfaThinkBefore(int client) {
    int frame=botFfaDepth++;
    if(frame>=sizeof(botFfaSavedRefs))return MRES_Ignored;
    for(int player=1;player<=MaxClients;player++)botFfaSavedRefs[frame][player]=INVALID_ENT_REFERENCE;
    if(!BotFreeForAllActive() || !BotFfaPlayer(client) || !IsFakeClient(client))return MRES_Ignored;
    // Snapshot the complete context first, including any enclosing bot's view.
    for(int player=1;player<=MaxClients;player++) {
        if(!BotFfaPlayer(player))continue;
        botFfaSavedRefs[frame][player]=EntIndexToEntRef(player);
        botFfaSavedTeams[frame][player]=GetEntProp(player,Prop_Send,"m_iTeamNum");
    }
    int ownTeam=BotFfaRealTeam(client);
    for(int player=1;player<=MaxClients;player++) {
        if(botFfaSavedRefs[frame][player]==INVALID_ENT_REFERENCE)continue;
        int perceivedTeam=player==client ? ownTeam : (ownTeam==3 ? 2 : 3);
        if(botFfaSavedTeams[frame][player]!=perceivedTeam)
            SetEntProp(player,Prop_Send,"m_iTeamNum",perceivedTeam);
    }
    return MRES_Ignored;
}

void RestoreBotFfaThinking() {
    if(botFfaDepth<=0)return;
    int frame=--botFfaDepth;
    if(frame>=sizeof(botFfaSavedRefs))return;
    for(int player=1;player<=MaxClients;player++) {
        int ref=botFfaSavedRefs[frame][player];
        botFfaSavedRefs[frame][player]=INVALID_ENT_REFERENCE;
        if(ref==INVALID_ENT_REFERENCE || EntRefToEntIndex(ref)!=player || !IsClientInGame(player))continue;
        int team=botFfaSavedTeams[frame][player];
        if(GetEntProp(player,Prop_Send,"m_iTeamNum")!=team)SetEntProp(player,Prop_Send,"m_iTeamNum",team);
    }
}

public MRESReturn BotFfaThinkAfter(int client) {
    RestoreBotFfaThinking();
    return MRES_Ignored;
}

void ReleaseBotFreeForAllHooks() {
    botFfaEnabled=false;
    while(botFfaDepth>0)RestoreBotFfaThinking();
    for(int client=1;client<=MaxClients;client++) {
        for(int hook=0;hook<4;hook++) {
            int id=botFfaThinkHooks[client][hook];
            botFfaThinkHooks[client][hook]=INVALID_HOOK_ID;
            if(id!=INVALID_HOOK_ID)DynamicHook.RemoveHook(id);
        }
    }
    delete botFfaUpdateHook;
    delete botFfaUpkeepHook;
    botFfaDepth=0;
}

public void BotFfaThinkHookRemoved(int id) {
    for(int client=1;client<=MaxClients;client++)
        for(int hook=0;hook<4;hook++)
            if(botFfaThinkHooks[client][hook]==id)botFfaThinkHooks[client][hook]=INVALID_HOOK_ID;
}

bool HookBotFreeForAllThinking(int client) {
    if(botFfaUpdateHook==null || botFfaUpkeepHook==null || !IsClientInGame(client)
        || !IsFakeClient(client) || IsClientSourceTV(client))return true;
    // Update and Upkeep are virtual methods. Entity hooks avoid rewriting their
    // executable prologues, which crashes this server's inline-detour installer.
    if(botFfaThinkHooks[client][0]==INVALID_HOOK_ID)
        botFfaThinkHooks[client][0]=botFfaUpdateHook.HookEntity(Hook_Pre,client,BotFfaThinkBefore,BotFfaThinkHookRemoved);
    if(botFfaThinkHooks[client][1]==INVALID_HOOK_ID)
        botFfaThinkHooks[client][1]=botFfaUpdateHook.HookEntity(Hook_Post,client,BotFfaThinkAfter,BotFfaThinkHookRemoved);
    if(botFfaThinkHooks[client][2]==INVALID_HOOK_ID)
        botFfaThinkHooks[client][2]=botFfaUpkeepHook.HookEntity(Hook_Pre,client,BotFfaThinkBefore,BotFfaThinkHookRemoved);
    if(botFfaThinkHooks[client][3]==INVALID_HOOK_ID)
        botFfaThinkHooks[client][3]=botFfaUpkeepHook.HookEntity(Hook_Post,client,BotFfaThinkAfter,BotFfaThinkHookRemoved);
    for(int hook=0;hook<4;hook++)if(botFfaThinkHooks[client][hook]==INVALID_HOOK_ID)return false;
    return true;
}

bool InstallBotFreeForAllHooks() {
    if(botFfaUpdateHook!=null)return true;
    if(GetFeatureStatus(FeatureType_Native,"DynamicHook.DynamicHook")!=FeatureStatus_Available)return false;
    GameData data=new GameData("corleon_match.games");
    if(data==null)return false;
    int update=data.GetOffset("Corleon_BotUpdate"),upkeep=data.GetOffset("Corleon_BotUpkeep");
    if(update<0 || upkeep<0) {
        delete data;
        return false;
    }
    botFfaUpdateHook=new DynamicHook(update,HookType_Entity,ReturnType_Void,ThisPointer_CBaseEntity);
    botFfaUpkeepHook=new DynamicHook(upkeep,HookType_Entity,ReturnType_Void,ThisPointer_CBaseEntity);
    delete data;
    if(botFfaUpdateHook!=null && botFfaUpkeepHook!=null) {
        LogMessage("FFA bot targeting: installing per-bot virtual Update/Upkeep hooks");
        bool ready=true;
        for(int client=1;client<=MaxClients && ready;client++) {
            if(IsClientInGame(client))ready=HookBotFreeForAllThinking(client);
        }
        if(ready) {
            LogMessage("FFA bot targeting: installed");
            return true;
        }
    }
    ReleaseBotFreeForAllHooks();
    return false;
}

bool PrepareFreeForAllBots() {
    for(int slot=0;slot<count;slot++) {
        if(bots[slot] && !InstallBotFreeForAllHooks()) {
            LogError("Free-for-all bot targeting unavailable; update Corleon bot gamedata for this CS:S build");
            return false;
        }
    }
    return true;
}
