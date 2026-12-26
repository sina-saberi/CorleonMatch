// Compile only for a disposable server: exercises the production admission path.
#include "../src/CorleonMatch.Agent/ServerPlugin/corleon_match.sp"
int admissionVictim;
public void OnAllPluginsLoaded() {
    RegServerCmd("sa_late",LateRosterAdmission);
    RegServerCmd("sa_death",OrdinaryDeath);
    RegServerCmd("sa_probe",AdmissionProbe);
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
