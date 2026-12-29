// Compile only for a disposable server: exercises the production admission path.
#include "../src/CorleonMatch.Agent/ServerPlugin/corleon_match.sp"
int admissionVictim;
public void OnAllPluginsLoaded() {
    RegServerCmd("sa_late",LateRosterAdmission);
    RegServerCmd("sa_death",OrdinaryDeath);
    RegServerCmd("sa_probe",AdmissionProbe);
    RegServerCmd("sa_ffa",FreeForAllProbe);
    RegServerCmd("sa_spawn",RandomSpawnProbe);
}
public Action LateRosterAdmission(int args) {
    admissionVictim=0;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsFakeClient(i)&&slots[i]>=0&&IsPlayerAlive(i)) {
        admissionVictim=i;break;
    }
    if(admissionVictim==0) { PrintToServer("SA_ERROR No living roster bot");return Plugin_Handled; }
    ForcePlayerSuicide(admissionVictim);
    warmupSpawnTeam[admissionVictim]=0;
    Admit(admissionVictim);
    return Plugin_Handled;
}
public Action OrdinaryDeath(int args) {
    if(admissionVictim>0&&IsClientInGame(admissionVictim)&&IsPlayerAlive(admissionVictim)) {
        ForcePlayerSuicide(admissionVictim);Admit(admissionVictim);
    }
    return Plugin_Handled;
}
public Action AdmissionProbe(int args) {
    PrintToServer("SA_STATE victim=%d alive=%d firstSpawn=%d remaining=%.1f kills=%d deaths=%d played=%d",
        admissionVictim,admissionVictim>0&&IsPlayerAlive(admissionVictim),
        admissionVictim>0?warmupSpawnTeam[admissionVictim]:0,deathmatchRemaining,
        sessionKills[0],sessionDeaths[0],sessionPlayed[0]);
    return Plugin_Handled;
}

public Action FreeForAllProbe(int args) {
    for(int a=1;a<=MaxClients;a++)for(int v=a+1;v<=MaxClients;v++)
        if(IsClientInGame(a)&&IsClientInGame(v)&&IsPlayerAlive(a)&&IsPlayerAlive(v)&&
           slots[a]>=0&&slots[v]>=0&&GetClientTeam(a)==GetClientTeam(v)) {
            int before=sessionKills[slots[a]];
            SDKHooks_TakeDamage(v,a,a,500.0,DMG_BULLET);
            PrintToServer("SA_FFA counted=%d",sessionKills[slots[a]]==before+1);
            return Plugin_Handled;
        }
    PrintToServer("SA_ERROR No same-team pair");return Plugin_Handled;
}
public Action RandomSpawnProbe(int args) {
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsPlayerAlive(i)&&slots[i]>=0) {
        float origin[3];GetClientAbsOrigin(i,origin);
        float nearest=100000.0;
        int entity=-1;
        while((entity=FindEntityByClassname(entity,GetClientTeam(i)==3?"info_player_counterterrorist":"info_player_terrorist"))!=-1) {
            float point[3];GetEntPropVector(entity,Prop_Data,"m_vecAbsOrigin",point);
            float distance=GetVectorDistance(origin,point);if(distance<nearest)nearest=distance;
        }
        if(nearest>128.0) { PrintToServer("SA_SPAWN moved=1 distance=%.1f",nearest);return Plugin_Handled; }
    }
    PrintToServer("SA_SPAWN moved=0");return Plugin_Handled;
}
