// Read the Source v16 NAV layout, including CS:S subversion 1 approach data.
// Valve filesystem access includes packaged/embedded navigation files.
// Layout reference: ValveSoftware/source-sdk-2013, src/game/server/nav_file.cpp.
enum struct WarmupNavArea {
    int id;
    int flags;
    float nw[3];
    float se[3];
    float neZ;
    float swZ;
    int firstEdge;
    int edgeCount;
    int place;
}
ArrayList warmupNavAreas, warmupNavEdges, warmupNavReachable;
StringMap warmupNavIndices;
bool warmupNavAttempted;
int warmupNavReadSize;

void ClearWarmupNavigation() {
    delete warmupNavAreas;delete warmupNavEdges;delete warmupNavReachable;delete warmupNavIndices;
}
void ResetWarmupNavigation() { ClearWarmupNavigation();warmupNavAttempted=false; }
bool NavSkip(File file,int bytes) {
    int position=file.Position;
    if(position<0||bytes<0||bytes>warmupNavReadSize-position)return false;
    // Read sequentially: relative seeks on packed engine files need not behave
    // like ordinary OS files. Keep the same bounded parsing for both sources.
    int discard[128];
    while(bytes>=4) {
        int entries=bytes/4;if(entries>sizeof(discard))entries=sizeof(discard);
        if(file.Read(discard,entries,4)!=entries)return false;bytes-=entries*4;
    }
    int value;while(bytes-->0)if(!file.ReadUint8(value))return false;
    return true;
}
bool NavList(File file,int itemSize,int limit) {
    int entries;
    return file.ReadInt32(entries)&&entries>=0&&entries<=limit&&NavSkip(file,entries*itemSize);
}
bool ReadWarmupNav(File file) {
    int magic,version,subversion,bspSize,flag,places,length,areaCount;
    warmupNavReadSize=file.Size();
    if(warmupNavReadSize<24||warmupNavReadSize>64*1024*1024||!file.ReadInt32(magic)||magic!=0xFEEDFACE||
       !file.ReadInt32(version)||version!=16||!file.ReadInt32(subversion)||(subversion!=0&&subversion!=1)||
       !file.ReadInt32(bspSize)||bspSize<=0||!file.ReadUint8(flag)||!file.ReadUint16(places)||places>2048)return false;
    for(int i=0;i<places;i++)if(!file.ReadUint16(length)||length<1||length>256||!NavSkip(file,length))return false;
    if(!file.ReadUint8(flag)||!file.ReadInt32(areaCount)||areaCount<1||areaCount>32768)return false;
    warmupNavAreas=new ArrayList(sizeof(WarmupNavArea));warmupNavEdges=new ArrayList();
    warmupNavReachable=new ArrayList();warmupNavIndices=new StringMap();
    for(int i=0;i<areaCount;i++) {
        WarmupNavArea area;
        if(!file.ReadInt32(area.id)||area.id<=0||!file.ReadInt32(area.flags)||
           file.Read(area.nw,3,4)!=3||file.Read(area.se,3,4)!=3)return false;
        int bits;
        if(!file.ReadInt32(bits))return false;area.neZ=view_as<float>(bits);
        if(!file.ReadInt32(bits))return false;area.swZ=view_as<float>(bits);
        for(int axis=0;axis<3;axis++)
            if(!(area.nw[axis]>-32768.0&&area.nw[axis]<32768.0&&area.se[axis]>-32768.0&&area.se[axis]<32768.0))return false;
        if(!(area.neZ>-32768.0&&area.neZ<32768.0&&area.swZ>-32768.0&&area.swZ<32768.0)||
           area.se[0]<area.nw[0]||area.se[1]<area.nw[1])return false;
        area.firstEdge=warmupNavEdges.Length;
        for(int dir=0;dir<4;dir++) {
            int connections,id;
            if(!file.ReadInt32(connections)||connections<0||connections>areaCount||warmupNavEdges.Length+connections>262144)return false;
            for(int edge=0;edge<connections;edge++){if(!file.ReadInt32(id)||id<=0)return false;warmupNavEdges.Push(id);}
        }
        area.edgeCount=warmupNavEdges.Length-area.firstEdge;
        int entries;
        if(!file.ReadUint8(entries)||!NavSkip(file,entries*17)||!file.ReadInt32(entries)||entries<0||entries>65536)return false;
        for(int encounter=0;encounter<entries;encounter++) {
            int spots;if(!NavSkip(file,10)||!file.ReadUint8(spots)||!NavSkip(file,spots*5))return false;
        }
        if(!file.ReadUint16(area.place)||area.place>places||!NavList(file,4,32768)||!NavList(file,4,32768)||
           !NavSkip(file,24)||!NavList(file,5,32768)||!NavSkip(file,4))return false;
        if(subversion==1&&(!file.ReadUint8(entries)||!NavSkip(file,entries*14)))return false;
        char key[16];IntToString(area.id,key,sizeof(key));int existing;
        if(warmupNavIndices.GetValue(key,existing))return false;
        warmupNavIndices.SetValue(key,i);warmupNavAreas.PushArray(area);
    }
    int ladders;
    return file.ReadInt32(ladders)&&ladders>=0&&ladders<=32768&&warmupNavReadSize-file.Position>=ladders*60;
}
void FindReachableWarmupNav() {
    int total=warmupNavAreas.Length;
    bool[] reached=new bool[total];
    ArrayList queue=new ArrayList();
    char classes[][]={"info_player_terrorist","info_player_counterterrorist","info_player_start","info_player_deathmatch"};
    for(int c=0;c<sizeof(classes);c++) {
        int entity=-1;
        while((entity=FindEntityByClassname(entity,classes[c]))!=-1) {
            float point[3];GetEntPropVector(entity,Prop_Data,"m_vecAbsOrigin",point);
            int nearest=-1;float best=512.0;
            for(int i=0;i<total;i++) {
                WarmupNavArea area;warmupNavAreas.GetArray(i,area);
                float center[3];for(int axis=0;axis<3;axis++)center[axis]=(area.nw[axis]+area.se[axis])*0.5;
                float distance=GetVectorDistance(point,center);
                if(distance<best){nearest=i;best=distance;}
            }
            if(nearest>=0&&!reached[nearest]){reached[nearest]=true;queue.Push(nearest);}
        }
    }
    for(int cursor=0;cursor<queue.Length;cursor++) {
        WarmupNavArea area;warmupNavAreas.GetArray(queue.Get(cursor),area);
        for(int i=0;i<area.edgeCount;i++) {
            char key[16];IntToString(warmupNavEdges.Get(area.firstEdge+i),key,sizeof(key));int next;
            if(warmupNavIndices.GetValue(key,next)&&!reached[next]){reached[next]=true;queue.Push(next);}
        }
    }
    for(int i=0;i<total;i++)if(reached[i]) {
        WarmupNavArea area;warmupNavAreas.GetArray(i,area);
        // Crouch/jump/avoid/transient/obstacle-top/cliff areas are not spawn floors.
        if((area.flags&(1|2|128|256|16384|32768))==0&&area.se[0]>area.nw[0]&&area.se[1]>area.nw[1])warmupNavReachable.Push(i);
    }
    delete queue;
}
bool LoadWarmupNavigation() {
    char map[128],path[160];GetCurrentMap(map,sizeof(map));Format(path,sizeof(path),"maps/%s.nav",map);
    File file=OpenFile(path,"rb",true,"MOD");
    if(file==null)file=OpenFile(path,"rb",true,"GAME");
    if(file==null)file=OpenFile(path,"rb",true,"BSP");
    if(file==null)file=OpenFile("maps/embed.nav","rb",true,"BSP");
    if(file==null)return false;
    bool valid=ReadWarmupNav(file);
    if(!valid)LogMessage("Warmup navigation rejected after %d areas at byte %d of %d on %s",warmupNavAreas==null?0:warmupNavAreas.Length,file.Position,warmupNavReadSize,map);
    delete file;
    if(valid){FindReachableWarmupNav();valid=warmupNavReachable.Length>0;}
    if(!valid){ClearWarmupNavigation();return false;}
    LogMessage("Warmup navigation: %d reachable spawn areas on %s",warmupNavReachable.Length,map);
    return true;
}
bool RandomWarmupNavPoint(float point[3]) {
    if(warmupNavReachable==null||warmupNavReachable.Length==0)return false;
    WarmupNavArea area;
    warmupNavAreas.GetArray(warmupNavReachable.Get(GetRandomInt(0,warmupNavReachable.Length-1)),area);
    float u=GetRandomFloat(0.1,0.9),v=GetRandomFloat(0.1,0.9);
    point[0]=area.nw[0]+u*(area.se[0]-area.nw[0]);point[1]=area.nw[1]+v*(area.se[1]-area.nw[1]);
    float north=area.nw[2]+u*(area.neZ-area.nw[2]),south=area.swZ+u*(area.se[2]-area.swZ);
    point[2]=north+v*(south-north);
    float start[3],end[3];start=point;end=point;start[2]+=24.0;end[2]-=48.0;
    Handle floor=TR_TraceRayFilterEx(start,end,MASK_PLAYERSOLID,RayType_EndPoint,WarmupTraceFilter);
    if(!TR_DidHit(floor)||TR_StartSolid(floor)){delete floor;return false;}
    float normal[3];TR_GetEndPosition(point,floor);TR_GetPlaneNormal(floor,normal);delete floor;
    point[2]+=2.0;
    if(normal[2]<0.7||!WarmupHullClear(point))return false;
    return true;
}
