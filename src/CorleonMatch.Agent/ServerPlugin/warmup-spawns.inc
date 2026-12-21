// Navigation areas provide map-wide placement. Collision-checked expansion from
// native spawns remains a fallback for absent/unsupported navigation files.
#define WARMUP_POINTS 256
float warmupPoints[WARMUP_POINTS][3];
int warmupPointCount, warmupPointAttempts;
float spawnProtectionUntil[MAXPLAYERS+1];
#include "warmup-navigation.inc"

bool PracticeWarmup() { return loaded&&StrEqual(phase,"Warmup")&&cfg.GetNum("warmupCombat",1)!=0; }
void ClearSpawnProtection() { for(int i=1;i<=MaxClients;i++)spawnProtectionUntil[i]=0.0; }
public bool WarmupTraceFilter(int entity,int mask,any data) {
    return entity==0||entity>MaxClients;
}
bool WarmupFloorSafe(const float point[3]) {
    if((TR_GetPointContents(point)&(CONTENTS_WATER|CONTENTS_SLIME))!=0)return false;
    int hurt=-1;
    while((hurt=FindEntityByClassname(hurt,"trigger_hurt"))!=-1) {
        if(HasEntProp(hurt,Prop_Data,"m_bDisabled")&&GetEntProp(hurt,Prop_Data,"m_bDisabled"))continue;
        float origin[3],mins[3],maxs[3];
        GetEntPropVector(hurt,Prop_Data,"m_vecAbsOrigin",origin);
        GetEntPropVector(hurt,Prop_Send,"m_vecMins",mins);GetEntPropVector(hurt,Prop_Send,"m_vecMaxs",maxs);
        if(point[0]+16.0>=origin[0]+mins[0]&&point[0]-16.0<=origin[0]+maxs[0]&&
           point[1]+16.0>=origin[1]+mins[1]&&point[1]-16.0<=origin[1]+maxs[1]&&
           point[2]+72.0>=origin[2]+mins[2]&&point[2]<=origin[2]+maxs[2])return false;
    }
    return true;
}
bool WarmupHullClear(const float point[3]) {
    float mins[3]={-16.0,-16.0,0.0},maxs[3]={16.0,16.0,72.0};
    Handle trace=TR_TraceHullFilterEx(point,point,mins,maxs,MASK_PLAYERSOLID,WarmupTraceFilter);
    bool clear=!TR_StartSolid(trace)&&!TR_AllSolid(trace);delete trace;
    return clear&&WarmupFloorSafe(point);
}
void AddWarmupPoint(const float point[3]) {
    if(!WarmupHullClear(point))return;
    for(int i=0;i<warmupPointCount;i++)if(GetVectorDistance(point,warmupPoints[i])<48.0)return;
    if(warmupPointCount<WARMUP_POINTS)warmupPoints[warmupPointCount++]=point;
    else warmupPoints[GetRandomInt(0,WARMUP_POINTS-1)]=point;
}
void SeedWarmupPoints() {
    if(!warmupNavAttempted){warmupNavAttempted=true;if(LoadWarmupNavigation())return;}
    if(warmupNavReachable!=null)return;
    if(warmupPointCount>0)return;
    char classes[][]={"info_player_terrorist","info_player_counterterrorist","info_player_start","info_player_deathmatch"};
    for(int c=0;c<sizeof(classes);c++) {
        int entity=-1;
        while((entity=FindEntityByClassname(entity,classes[c]))!=-1) {
            float point[3];GetEntPropVector(entity,Prop_Data,"m_vecAbsOrigin",point);point[2]+=2.0;AddWarmupPoint(point);
        }
    }
    ExpandWarmupPoints(512);
}
void ExpandWarmupPoints(int attempts) {
    if(warmupNavReachable!=null)return;
    float mins[3]={-16.0,-16.0,0.0},maxs[3]={16.0,16.0,72.0};
    for(int a=0;a<attempts&&warmupPointCount>0&&warmupPointAttempts<8192;a++,warmupPointAttempts++) {
        int seed=GetRandomInt(0,warmupPointCount-1);
        float start[3],end[3];start=warmupPoints[seed];start[2]+=18.0;end=start;
        float angle=GetRandomFloat(0.0,6.283185),distance=GetRandomFloat(64.0,384.0);
        end[0]+=Cosine(angle)*distance;end[1]+=Sine(angle)*distance;
        Handle path=TR_TraceHullFilterEx(start,end,mins,maxs,MASK_PLAYERSOLID,WarmupTraceFilter);
        bool blocked=TR_DidHit(path)||TR_StartSolid(path);delete path;if(blocked)continue;
        float down[3];down=end;down[2]-=96.0;
        Handle floor=TR_TraceRayFilterEx(end,down,MASK_PLAYERSOLID,RayType_EndPoint,WarmupTraceFilter);
        if(!TR_DidHit(floor)||TR_StartSolid(floor)){delete floor;continue;}
        float point[3],normal[3];TR_GetEndPosition(point,floor);TR_GetPlaneNormal(floor,normal);delete floor;
        if(normal[2]<0.7)continue;point[2]+=2.0;AddWarmupPoint(point);
    }
}
void RandomWarmupSpawn(int client) {
    SeedWarmupPoints();
    bool selected;float best=-1.0,chosen[3];
    for(int a=0;a<48;a++) {
        float candidate[3];
        if(warmupNavReachable!=null){if(!RandomWarmupNavPoint(candidate))continue;}
        else {if(warmupPointCount==0)break;candidate=warmupPoints[GetRandomInt(0,warmupPointCount-1)];if(!WarmupHullClear(candidate))continue;}
        float closest=100000.0;
        for(int i=1;i<=MaxClients;i++)if(i!=client&&IsClientInGame(i)&&IsPlayerAlive(i)&&GetClientTeam(i)>1) {
            float origin[3];GetClientAbsOrigin(i,origin);float distance=GetVectorDistance(origin,candidate);
            if(distance<closest)closest=distance;
        }
        if(closest<48.0)continue;
        if(closest>best){selected=true;chosen=candidate;best=closest;}
        if(closest>=128.0)break;
    }
    if(selected) {
        float angles[3],velocity[3];angles[1]=GetRandomFloat(-180.0,180.0);
        TeleportEntity(client,chosen,angles,velocity);
    }
}
bool SpawnProtected(int client) { return PracticeWarmup()&&spawnProtectionUntil[client]>GetGameTime(); }
void ObserveWarmupInput(int client,int buttons,int weapon,const float velocity[3]) {
    if(!SpawnProtected(client))return;
    if((buttons&(IN_ATTACK|IN_ATTACK2|IN_USE|IN_RELOAD|IN_JUMP|IN_DUCK|IN_FORWARD|IN_BACK|IN_MOVELEFT|IN_MOVERIGHT))!=0||
       weapon>0||FloatAbs(velocity[0])>0.1||FloatAbs(velocity[1])>0.1||FloatAbs(velocity[2])>0.1)spawnProtectionUntil[client]=0.0;
}
