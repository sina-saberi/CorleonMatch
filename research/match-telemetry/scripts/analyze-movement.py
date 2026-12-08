import json,math,collections,bisect,pathlib,sys
def analyze(records,events,entity_uid,rate=66.6667,max_gap=16,max_speed=400):
    rounds=[]; start=None
    for e in events:
        if e['event']=='round_start':start=e['tick']
        elif e['event']=='round_end':
            if start is not None and e['fields']['winner'] in (2,3):rounds.append((start,e['tick']))
            start=None
    starts=[r[0] for r in rounds]
    def rid(t):
        i=bisect.bisect_right(starts,t)-1
        return i if i>=0 and t<=rounds[i][1] else None
    deaths=collections.defaultdict(list)
    for e in events:
        if e['event']=='player_death':deaths[e['fields']['userid']].append(e['tick'])
    state={}; samples=collections.defaultdict(dict); diag=collections.Counter()
    for r in records:
        ent=r.get('entity')
        if ent not in entity_uid:continue
        if r['kind']=='entityDelete':
            state.pop(ent,None);continue
        if r['kind']!='entityUpdate' or r.get('class')!='DT_CSPlayer':continue
        s=state.setdefault(ent,{'generation':0})
        if r.get('updateType')==2 and r.get('handle')!=s.get('handle'):
            s={'handle':r['handle'],'generation':s['generation']+1};state[ent]=s
        props={p['name']:p['value'] for p in r['properties']}
        for key in ('DT_BasePlayer.m_lifeState','DT_BasePlayer.m_iHealth','DT_BaseEntity.m_iTeamNum','DT_CSPlayer.m_angEyeAngles[0]','DT_CSPlayer.m_angEyeAngles[1]'):
            if key in props:s[key]=props[key]
        pos=props.get('DT_CSNonLocalPlayerExclusive.m_vecOrigin',props.get('DT_CSLocalPlayerExclusive.m_vecOrigin'))
        if pos is None:continue
        if not isinstance(pos,list) or len(pos)!=3 or not all(isinstance(v,(int,float)) and math.isfinite(v) for v in pos):
            diag['invalidPositions']+=1;continue
        t=r['tick'];uid=entity_uid[ent];i=rid(t)
        if i is None:continue
        if t in samples[uid]:diag['duplicateTickPositions']+=1
        samples[uid][t]={'tick':t,'round':i,'position':pos,'generation':s['generation'],'life':s.get('DT_BasePlayer.m_lifeState'),'health':s.get('DT_BasePlayer.m_iHealth'),'team':s.get('DT_BaseEntity.m_iTeamNum'),'pitch':s.get('DT_CSPlayer.m_angEyeAngles[0]'),'yaw':s.get('DT_CSPlayer.m_angEyeAngles[1]')}
    stats={}; heat=collections.defaultdict(float); allpos={}
    for uid,bytick in samples.items():
        rows=sorted(bytick.values(),key=lambda x:x['tick']); allpos[uid]=rows
        prev=None; distance=seconds=0; accepted=0; count=0; max_observed=0
        for r in rows:
            t=r['tick'];i=r['round']; p=r['position']; ds=deaths[uid];j=bisect.bisect_left(ds,rounds[i][0])
            dead=j<len(ds) and ds[j]<t
            if r['life']!=0 or r['health'] is None or r['health']<=0 or r['team'] not in (2,3) or dead:
                diag['excludedNotConfirmedAlive']+=1;prev=None;continue
            count+=1
            if prev is not None and prev['round']==i and prev['generation']==r['generation'] and prev['team']==r['team']:
                dt=t-prev['tick'];d=math.dist(p[:2],prev['position'][:2])
                if 0<dt<=max_gap and d/(dt/rate)<=max_speed:
                    distance+=d;seconds+=dt/rate;accepted+=1;max_observed=max(max_observed,d/(dt/rate))
                    heat[(uid,math.floor(prev['position'][0]/128),math.floor(prev['position'][1]/128))]+=dt/rate
                else:diag['excludedDiscontinuity']+=1
            prev=r
        stats[str(uid)]={'alivePositionSamples':count,'acceptedSegments':accepted,'horizontalDistanceUnits':round(distance,3),'observedSegmentSeconds':round(seconds,3),'meanSegmentSpeed':round(distance/seconds,3) if seconds else None,'maxSegmentSpeed':round(max_observed,3)}
    locations=[]
    for e in events:
        if e['event']!='player_death' or rid(e['tick']) is None:continue
        f=e['fields'];t=e['tick'];item={'tick':t,'victim':f['userid'],'attacker':f['attacker']}
        for role,u in [('victim',f['userid']),('attacker',f['attacker'])]:
            rows=allpos.get(u,[]);j=bisect.bisect_right([r['tick'] for r in rows],t)-1
            if j>=0 and t-rows[j]['tick']<=max_gap and rows[j]['round']==rid(t):
                item[role+'Position']=rows[j]['position'];item[role+'AgeTicks']=t-rows[j]['tick']
            else:diag['unresolvedDeathLocation']+=1
        locations.append(item)
    return {'completedRounds':len(rounds),'tickRateAssumption':rate,'maxGapTicks':max_gap,'maxHorizontalSpeedPolicy':max_speed,'players':stats,'diagnostics':dict(diag),'heatmap':[{'uid':k[0],'cellX':k[1],'cellY':k[2],'observedSeconds':round(v,3)} for k,v in sorted(heat.items())],'deathLocations':locations,'bombPlants':[{'tick':e['tick'],**e['fields']} for e in events if e['event']=='bomb_planted' and rid(e['tick']) is not None]}
def overview(x,y,ox=-2440,oy=3383,scale=4.4):
    return ((x-ox)/scale,(oy-y)/scale)
if __name__=='__main__':
    native=json.load(open(sys.argv[1]));events=json.load(open(sys.argv[2]))['events']
    print(json.dumps(analyze(native['records'],events,{2:3,3:4,4:5,5:6}),indent=2))
