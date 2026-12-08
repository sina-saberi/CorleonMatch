import importlib.util,pathlib,math
p=pathlib.Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('movement',p/'analyze-movement.py')
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
def event(t,n,**f):return {'tick':t,'event':n,'fields':f}
def pos(t,x,life=0,entity=2,handle=1):
 return {'kind':'entityUpdate','class':'DT_CSPlayer','entity':entity,'tick':t,'updateType':2,'handle':handle,'properties':[{'name':k,'value':v} for k,v in [('DT_CSNonLocalPlayerExclusive.m_vecOrigin',[x,0,0]),('DT_BasePlayer.m_lifeState',life),('DT_BasePlayer.m_iHealth',100 if life==0 else 0),('DT_BaseEntity.m_iTeamNum',2)]]}
events=[event(1,'round_start'),event(5,'player_death',userid=3,attacker=4),event(10,'round_end',winner=3),event(20,'round_start'),event(30,'round_end',winner=2),event(40,'round_start')]
records=[pos(1,0),pos(2,1),pos(2,1),pos(3,1000),pos(4,1001),pos(6,1002),pos(20,0),pos(21,1),pos(22,2,entity=1),pos(23,3,handle=2),pos(24,4,handle=2),pos(40,100)]
r=m.analyze(records,events,{2:3},rate=10,max_gap=2,max_speed=100)
s=r['players']['3']
assert r['completedRounds']==2
assert s['horizontalDistanceUnits']==4 and s['acceptedSegments']==4
assert r['diagnostics']['duplicateTickPositions']==1
assert r['diagnostics']['excludedDiscontinuity']==1
assert r['diagnostics']['excludedNotConfirmedAlive']==1
assert r['deathLocations'][0]['victimPosition']==[1001,0,0]
assert 'attackerPosition' not in r['deathLocations'][0]
assert m.overview(-2440,3383)==(0,0)
assert all(math.isclose(a,b) for a,b in zip(m.overview(-1990,2933),(450/4.4,450/4.4)))
print('PASS: duplicate snapshots, teleport rejection, death exclusion, round/handle breaks, spectator/incomplete exclusion, location age and unrotated coordinate arithmetic')
