// Isolated native score observation. Never install this on an Agent-owned server.
#pragma semicolon 1
#pragma newdecls required
#include <sourcemod>
#include <sdktools>
#include <cstrike>
public Plugin myinfo = { name="Warmup score probe", author="CorleonMatch", version="1.0.0" };
public void OnPluginStart() {
    RegServerCmd("wp_probe",Probe);
    RegServerCmd("wp_killteam",KillTeam);
    RegServerCmd("wp_commence",Commence);
}
public Action Probe(int args) {
    ConVar ignore=FindConVar("mp_ignore_round_win_conditions");
    int ctAlive,tAlive;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsPlayerAlive(i)) {
        if(GetClientTeam(i)==3)ctAlive++;
        if(GetClientTeam(i)==2)tAlive++;
    }
    PrintToServer("WP_SCORE tick=%d ct=%d t=%d engineCt=%d engineT=%d ignore=%d aliveCt=%d aliveT=%d",
        GetGameTickCount(),GetTeamScore(3),GetTeamScore(2),CS_GetTeamScore(3),CS_GetTeamScore(2),ignore==null?-1:ignore.IntValue,ctAlive,tAlive);
    return Plugin_Handled;
}
public Action KillTeam(int args) {
    char argument[8];GetCmdArg(1,argument,sizeof(argument));int team=StringToInt(argument);
    if(team!=2&&team!=3)return Plugin_Handled;
    for(int i=1;i<=MaxClients;i++)if(IsClientInGame(i)&&IsFakeClient(i)&&!IsClientSourceTV(i)&&IsPlayerAlive(i)&&GetClientTeam(i)==team)ForcePlayerSuicide(i);
    return Plugin_Handled;
}
public Action Commence(int args) {
    CS_TerminateRound(1.0,CSRoundEnd_GameStart);
    return Plugin_Handled;
}
