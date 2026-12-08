#include <sourcemod>
#include <cstrike>
#pragma newdecls required
public Plugin myinfo = {name="Corleon economy research", author="Corleon", description="Read-only purchase observations", version="0.1"};
int seq;
char path[PLATFORM_MAX_PATH];
int prev[MAXPLAYERS+1];
bool known[MAXPLAYERS+1];
public void OnPluginStart() {
 BuildPath(Path_SM,path,sizeof(path),"logs/corleon-economy-research.log");
 HookEventEx("item_purchase",Purchase,EventHookMode_Post);
 HookEventEx("item_pickup",Pickup,EventHookMode_Post);
 RegServerCmd("corleon_research_prices",Prices);
}
int Money(int c) { return GetEntProp(c,Prop_Send,"m_iAccount"); }
bool Valid(int c) { return c>0 && c<=MaxClients && IsClientInGame(c) && !IsClientSourceTV(c); }
public void OnClientDisconnect(int c) { known[c]=false; }
public Action CS_OnBuyCommand(int c,const char[] weapon) {
 if(Valid(c)) LogToFileEx(path,"attempt seq=%d tick=%d uid=%d item=%s money=%d",++seq,GetGameTickCount(),GetClientUserId(c),weapon,Money(c));
 return Plugin_Continue;
}
public Action CS_OnGetWeaponPrice(int c,const char[] weapon,int &price) {
 if(Valid(c)) LogToFileEx(path,"quote tick=%d uid=%d item=%s price=%d",GetGameTickCount(),GetClientUserId(c),weapon,price);
 return Plugin_Continue;
}
public void Purchase(Event e,const char[] n,bool b) { int c=GetClientOfUserId(e.GetInt("userid")); char item[64]; e.GetString("weapon",item,sizeof(item)); if(Valid(c)) LogToFileEx(path,"purchase_event tick=%d uid=%d item=%s money=%d",GetGameTickCount(),GetClientUserId(c),item,Money(c)); }
public void Pickup(Event e,const char[] n,bool b) { int c=GetClientOfUserId(e.GetInt("userid")); char item[64]; e.GetString("item",item,sizeof(item)); if(Valid(c)) LogToFileEx(path,"pickup tick=%d uid=%d item=%s money=%d",GetGameTickCount(),GetClientUserId(c),item,Money(c)); }
public void OnGameFrame() { for(int c=1;c<=MaxClients;c++) { if(!Valid(c)) { known[c]=false; continue; } int m=Money(c); if(!known[c] || m!=prev[c]) { LogToFileEx(path,"balance tick=%d uid=%d known=%d before=%d after=%d",GetGameTickCount(),GetClientUserId(c),known[c],prev[c],m); prev[c]=m;known[c]=true; } } }
public Action Prices(int args) { int c=0; for(int i=1;i<=MaxClients;i++) if(Valid(i)) {c=i;break;} if(!c) {PrintToServer("No player for price query");return Plugin_Handled;} for(int i=1;i<=view_as<int>(CSWeapon_NIGHTVISION);i++) { CSWeaponID id=view_as<CSWeaponID>(i); if(!CS_IsValidWeaponID(id)) continue; char alias[64]; CS_WeaponIDToAlias(id,alias,sizeof(alias)); LogToFileEx(path,"catalog id=%d item=%s price=%d",i,alias,CS_GetWeaponPrice(c,id,true)); } return Plugin_Handled; }
