#include <sourcemod>
#include <cstrike>
#include <dhooks>
#pragma newdecls required
public Plugin myinfo={name="Corleon buy boundary research",author="Corleon",description="Observe balance before and after buy calls",version="0.1"};
DynamicDetour buy;
char path[PLATFORM_MAX_PATH];
int depth[MAXPLAYERS+1], before[MAXPLAYERS+1], uid[MAXPLAYERS+1], tick[MAXPLAYERS+1], seq;
char item[MAXPLAYERS+1][64];
public void OnPluginStart(){
 BuildPath(Path_SM,path,sizeof(path),"logs/corleon-buy-boundary.log");
 GameData conf=new GameData("sm-cstrike.games");
 if(conf==null) SetFailState("Missing cstrike gamedata");
 buy=new DynamicDetour(Address_Null,CallConv_THISCALL,ReturnType_Int,ThisPointer_CBaseEntity);
 if(!buy.SetFromConf(conf,SDKConf_Signature,"HandleCommand_Buy_Internal")) SetFailState("Missing buy signature");
 delete conf;
 buy.AddParam(HookParamType_CharPtr);
 if(!buy.Enable(Hook_Pre,PreBuy)||!buy.Enable(Hook_Post,PostBuy)) SetFailState("Cannot enable buy observer");
 LogToFileEx(path,"observer_ready");
 RegServerCmd("corleon_research_prices",Prices);
}
bool Valid(int c){return c>0&&c<=MaxClients&&IsClientInGame(c)&&!IsClientSourceTV(c);}
int Money(int c){return GetEntProp(c,Prop_Send,"m_iAccount");}
public MRESReturn PreBuy(int c,DHookReturn ret,DHookParam p){
 if(!Valid(c)) return MRES_Ignored;
 if(depth[c]++==0){before[c]=Money(c);uid[c]=GetClientUserId(c);tick[c]=GetGameTickCount();item[c][0]=0;}
 return MRES_Ignored;
}
public MRESReturn PostBuy(int c,DHookReturn ret,DHookParam p){
 if(!Valid(c)||depth[c]<=0)return MRES_Ignored;
 if(--depth[c]==0&&uid[c]==GetClientUserId(c)){
 int after=Money(c);
 LogToFileEx(path,"buy seq=%d tick=%d uid=%d item=%s before=%d after=%d delta=%d result=%d",++seq,tick[c],uid[c],item[c],before[c],after,before[c]-after,ret.Value);
 }
 return MRES_Ignored;
}
public Action CS_OnBuyCommand(int c,const char[] weapon){if(Valid(c)){strcopy(item[c],sizeof(item[]),weapon);LogToFileEx(path,"alias tick=%d uid=%d item=%s depth=%d",GetGameTickCount(),GetClientUserId(c),weapon,depth[c]);}return Plugin_Continue;}
public void OnClientDisconnect(int c){depth[c]=0;}
public Action Prices(int args){
 int c=0;for(int i=1;i<=MaxClients;i++)if(Valid(i)){c=i;break;}
 if(!c)return Plugin_Handled;
 for(int i=1;i<=view_as<int>(CSWeapon_NIGHTVISION);i++){
 CSWeaponID id=view_as<CSWeaponID>(i);if(!CS_IsValidWeaponID(id))continue;
 char alias[64];CS_WeaponIDToAlias(id,alias,sizeof(alias));
 LogToFileEx(path,"catalog id=%d item=%s price=%d",i,alias,CS_GetWeaponPrice(c,id,true));
 }
 return Plugin_Handled;
}
