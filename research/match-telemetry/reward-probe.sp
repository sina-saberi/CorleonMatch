#include <sourcemod>
#include <cstrike>
#pragma newdecls required
public Plugin myinfo={name="Corleon reward research",author="Corleon",description="Isolated scripted round outcomes",version="0.1"};
char path[PLATFORM_MAX_PATH];
int stage, last[MAXPLAYERS+1];
bool known[MAXPLAYERS+1];
public void OnPluginStart(){
 BuildPath(Path_SM,path,sizeof(path),"logs/corleon-reward-research.log");
 HookEvent("round_start",Start);HookEvent("round_end",End);
}
bool Valid(int c){return c>0&&c<=MaxClients&&IsClientInGame(c)&&!IsClientSourceTV(c);}
public void OnGameFrame(){for(int c=1;c<=MaxClients;c++){if(!Valid(c)){known[c]=false;continue;}int m=GetEntProp(c,Prop_Send,"m_iAccount");if(!known[c]||last[c]!=m){LogToFileEx(path,"balance tick=%d uid=%d team=%d known=%d before=%d after=%d",GetGameTickCount(),GetClientUserId(c),GetClientTeam(c),known[c],last[c],m);last[c]=m;known[c]=true;}}}
public void Start(Event e,const char[] n,bool b){
 int t=0,ct=0;for(int c=1;c<=MaxClients;c++)if(Valid(c)){if(GetClientTeam(c)==2)t++;if(GetClientTeam(c)==3)ct++;}
 if(t<1||ct<1||stage>=9)return;
 LogToFileEx(path,"start tick=%d stage=%d",GetGameTickCount(),stage);
 CreateTimer(1.0,Force,stage,TIMER_FLAG_NO_MAPCHANGE);
}
public Action Force(Handle timer,int expected){
 if(expected!=stage)return Plugin_Stop;
 CSRoundEndReason reason=CSRoundEnd_CTWin;
 if(stage==6)reason=CSRoundEnd_TerroristWin;
 if(stage==7)reason=CSRoundEnd_TargetBombed;
 if(stage==8)reason=CSRoundEnd_BombDefused;
 LogToFileEx(path,"force tick=%d stage=%d reason=%d",GetGameTickCount(),stage,reason);
 stage++;CS_TerminateRound(1.0,reason);
 return Plugin_Stop;
}
public void End(Event e,const char[] n,bool b){LogToFileEx(path,"end tick=%d stage=%d winner=%d reason=%d",GetGameTickCount(),stage,e.GetInt("winner"),e.GetInt("reason"));}
