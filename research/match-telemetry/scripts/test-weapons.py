import importlib.util,pathlib
p=pathlib.Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('analyzer',p/'analyze-weapons.py')
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
teams={3:2,4:3,5:3,6:2}
r=m.analyze((p.parent/'fixtures'/'weapon-events.txt').read_text().splitlines(),teams)
assert r['completedRounds']==14
assert tuple(sum(x.get(k,0) for x in r['playersWeapons']) for k in ('shots','matchedHitShots','enemyDamageEvents','kills','headshotKills'))==(471,131,135,35,12)
assert not r['diagnostics'].get('unresolvedEnemyHits',0)
assert not r['diagnostics'].get('ambiguousShotKeys',0)
synthetic="""round_start tick=1
fire tick=2 uid=3 weapon=ak47
hurt tick=2 attacker=3 victim=4 weapon=ak47
hurt tick=2 attacker=3 victim=5 weapon=ak47
hurt tick=2 attacker=3 victim=6 weapon=ak47
fire tick=3 uid=3 weapon=ak47
fire tick=4 uid=3 weapon=ak47
fire tick=4 uid=3 weapon=ak47
hurt tick=4 attacker=3 victim=4 weapon=ak47
hurt tick=5 attacker=3 victim=4 weapon=ak47
fire tick=6 uid=3 weapon=hegrenade
round_end tick=7 winner=2
fire tick=8 uid=3 weapon=ak47
round_start tick=9
fire tick=10 uid=3 weapon=ak47"""
s=m.analyze(synthetic.splitlines(),teams)
x=s['playersWeapons'][0]
assert (x['shots'],x['matchedHitShots'],x['enemyDamageEvents'])==(4,1,4)
assert s['diagnostics']['unresolvedEnemyHits']==2
assert s['diagnostics']['ambiguousShotKeys']==1
assert s['diagnostics']['friendlyOrSelfHits']==1
assert s['diagnostics']['nonFirearmFire']==1
print('PASS: 14 rounds; 471 shots; 131 matched hit shots; 135 enemy damage events; 35 kills; synthetic multi-hit, ambiguity, exclusion tests')
