import json,pathlib,collections,re
p=pathlib.Path(__file__).parent
d=json.load((p/'native-match.json').open())
ids=json.load((p/'resolved-identities.json').open())
rounds=json.load((p/'reconstructed-rounds.json').open())['rounds']
sessions=ids['sessions']; states={}; changes=[]; discrepancies=collections.Counter(); entityhealth={}; comparisons=0
def session(slot,t):
 c=[s for s in sessions if s['entity']==slot and s['startTick']<=t and (s['endTick'] is None or t<s['endTick'])]
 return c[0] if len(c)==1 else None
def rnd(t):
 return next((r for r in rounds if r['startTick']<=t<=r['endTick']),None)
for r in d['records']:
 if r['kind']!='entityUpdate':continue
 t=r['tick']
 if r['class']=='DT_CSPlayer':
  for v in r['properties']:
   if v['name'].endswith('.m_iHealth'):entityhealth[r['entity']]=(t,v['value'])
 if r['class']!='DT_CSPlayerResource':continue
 for v in r['properties']:
  m=re.fullmatch(r'm_iHealth\.(\d+)',v['name'])
  if not m:continue
  slot=int(m[1]);s=session(slot,t);h=v['value']
  if not s:continue
  key=s['userid'];rr=rnd(t);number=rr['number'] if rr else None
  old=states.get(key);states[key]=(h,number,t)
  if slot in entityhealth:
   et,eh=entityhealth[slot]
   if 0<=t-et<=8 and h>0:
    comparisons+=1;discrepancies['double' if eh==2*h else 'different']+=1
  if old is None or old[1]!=number or number is None or h>=old[0]:continue
  changes.append({'tick':t,'round':number,'victimId':key,'victimIdentity':s['identity'],'victim':s['name'],'healthBefore':old[0],'healthAfter':h,'observedHealthLoss':old[0]-h,'attackerId':None,'attribution':'unknown','source':'playerResource','confidence':'observed_net_change'})
# Do not assign nonfatal or fatal damage to a killer without an independent damage source.
out={'healthChanges':changes,'diagnostics':{'pairedHealthObservations':comparisons,'comparison':dict(discrepancies),'attackerAttribution':'unavailable','note':'Net sampled health loss, not exact hit damage. No ADR or assists calculated.'}}
(p/'reconstructed-damage.json').write_text(json.dumps(out,indent=2))
print(out['diagnostics']);print('changes',len(changes),'observed loss',sum(c['observedHealthLoss'] for c in changes))
print('human',[(c['tick'],c['healthBefore'],c['healthAfter'],c['observedHealthLoss']) for c in changes if c['victimId'] in (3,16)])
