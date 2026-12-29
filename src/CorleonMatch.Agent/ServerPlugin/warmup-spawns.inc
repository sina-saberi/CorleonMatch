// Navigation areas provide map-wide placement. Collision-checked expansion from
// native spawns remains a fallback for absent/unsupported navigation files.
#define WARMUP_POINTS 256
float warmupPoints[WARMUP_POINTS][3];
int warmupPointCount, warmupPointAttempts;
#include "warmup-navigation.inc"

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
// Supply presets for maps without an upstream or host file. CSS:DM chooses
// the actual spawn, handles occupied locations, and owns the respawn cycle.
bool EnsureCssdmSpawnFile()
{
    char game[64], map[64], display[64], path[PLATFORM_MAX_PATH], temporary[PLATFORM_MAX_PATH];
    GetGameFolderName(game, sizeof(game));
    GetCurrentMap(map, sizeof(map));
    GetMapDisplayName(map, display, sizeof(display));
    Format(path, sizeof(path), "cfg/cssdm/spawns/%s/%s.txt", game, display);
    if (FileExists(path)) return true;

    SeedWarmupPoints();
    for (int attempt=0; warmupNavReachable!=null && attempt<4096 && warmupPointCount<WARMUP_POINTS; attempt++)
    {
        float point[3];
        if (RandomWarmupNavPoint(point)) AddWarmupPoint(point);
    }
    if (warmupPointCount < 2) return false;

    Format(temporary, sizeof(temporary), "%s.corleon.tmp", path);
    File file = OpenFile(temporary, "wt");
    if (file == null) return false;
    bool written = true;
    for (int i=0; i<warmupPointCount; i++)
    {
        if (!file.WriteLine("%.2f %.2f %.2f 0.0 %.2f 0.0",
            warmupPoints[i][0], warmupPoints[i][1], warmupPoints[i][2], GetRandomFloat(-180.0, 180.0)))
        {
            written = false;
            break;
        }
    }
    delete file;
    if (written && !FileExists(path) && RenameFile(path, temporary)) return true;
    DeleteFile(temporary);
    return FileExists(path);
}
