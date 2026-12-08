import importlib.util,pathlib
p=pathlib.Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('utility',p/'analyze-utility.py')
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
r=m.analyze((p.parent/'fixtures'/'utility-events.txt').read_text().splitlines())
d=r['diagnostics']
assert r['completedRounds']==5
assert d['throws']==d['matchedSpawns']==d['matchedDetonations']==5
assert (d['he_enemy_reportedDamage'],d['he_friendly_reportedDamage'],d['he_self_reportedDamage'])==(85,54,42)
assert (d['flash_friendly_count'],d['flash_self_count'])==(1,1)
assert not d.get('unresolvedBlinds',0)
rows="""round_start tick=1
throw tick=2 uid=3 team=2 weapon=flashbang
spawn tick=9 uid=3 ref=100 class=flashbang_projectile
blind tick=20 victim=4 team=3 duration=2.5
detonate tick=20 uid=3 event=flashbang_detonate
destroy tick=20 uid=3 ref=100
throw tick=21 uid=3 team=2 weapon=flashbang
throw tick=22 uid=4 team=3 weapon=flashbang
spawn tick=28 uid=3 ref=101 class=flashbang_projectile
spawn tick=29 uid=4 ref=102 class=flashbang_projectile
blind tick=40 victim=5 team=3 duration=3.0
detonate tick=40 uid=3 event=flashbang_detonate
detonate tick=40 uid=4 event=flashbang_detonate
blind tick=41 victim=5 team=3 duration=1.0
round_end tick=50 winner=2
throw tick=51 uid=3 team=2 weapon=hegrenade
round_start tick=60
throw tick=61 uid=3 team=2 weapon=hegrenade"""
s=m.analyze(rows.splitlines())['diagnostics']
assert s['throws']==3 and s['matchedSpawns']==3 and s['matchedDetonations']==3
assert s['flash_enemy_count']==1 and s['unresolvedBlinds']==2
print('PASS: five real lifecycles; damage categories; synthetic enemy flash, simultaneous detonations, missing detonation and round exclusions')
