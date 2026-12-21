// Temporary recovery for the already-verified, unrecorded acceptance run only.
// No hooks, phase overrides, score edits or automatic startup action.
#pragma semicolon 1
#pragma newdecls required
#include <sourcemod>
#include <cstrike>
public Plugin myinfo = {name="Corleon scoped admission recovery",author="CorleonMatch",version="1.0.0"};
bool used;
int targetUser,targetSerial;
char result[96]="not requested";
public void OnPluginStart() { RegServerCmd("cm_admit_prestart_once",AdmitOnce);RegServerCmd("cm_admit_prestart_result",Result); }
public Action Result(int args) { PrintToServer("ADMISSION_RECOVERY %s",result);return Plugin_Handled; }
public Action AdmitOnce(int args) {
    if(used||args!=2){PrintToServer("ADMISSION_RECOVERY rejected");return Plugin_Handled;}
    char first[16],second[16];GetCmdArg(1,first,sizeof(first));GetCmdArg(2,second,sizeof(second));
    targetUser=StringToInt(first);targetSerial=StringToInt(second);used=true;
    strcopy(result,sizeof(result),"scheduled");RequestFrame(RecoverSpawnFrame);
    PrintToServer("ADMISSION_RECOVERY scheduled");return Plugin_Handled;
}
public void RecoverSpawnFrame(any ignored) {
    int userid=targetUser,serial=targetSerial,client=GetClientOfUserId(userid);
    if(client<=0||!IsClientInGame(client)||IsFakeClient(client)||GetClientSerial(client)!=serial||
       GetSteamAccountID(client,true)==0||GetClientTeam(client)!=2||IsPlayerAlive(client)) {
        strcopy(result,sizeof(result),"player state changed");return;
    }
    char status[8192];ServerCommandEx(status,sizeof(status),"cm_status");
    char row[256];Format(row,sizeof(row),"\"playerId\":\"a76ac55e-126f-4239-9991-72927a8e163e\",\"userId\":%d,\"serial\":%d,\"team\":2,\"alive\":false,\"ready\":false",userid,serial);
    if(StrContains(status,"\"runId\":\"20f94738-631a-4e42-b3b9-14710a385e48\",\"phase\":\"Warmup\",\"mapIndex\":0")<0||
       StrContains(status,"\"alpha\":0,\"bravo\":0,\"map\":\"de_dust2\",\"recording\":false")<0||StrContains(status,row)<0) {
        strcopy(result,sizeof(result),"pre-start evidence changed");return;
    }
    CS_RespawnPlayer(client);strcopy(result,sizeof(result),"initial spawn supplied");
}
