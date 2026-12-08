import json,pathlib,struct,re,collections
p=pathlib.Path(__file__).parent
sessions={}; slots={}; changes=[]
for line in (p/'userinfo.tsv').read_text().splitlines():
 t,slot,has,h=line.split('\t');t=int(t);slot=int(slot)+1
 if not int(has):continue
 b=bytes.fromhex(h)
 if len(b)!=132:raise ValueError('unsupported userinfo layout')
 name=b[:32].split(b'\0')[0].decode(errors='replace');uid=struct.unpack_from('<I',b,32)[0];net=b[36:69].split(b'\0')[0].decode()
 m=re.fullmatch(r'\[U:1:(\d+)\]',net)
 identity=str(76561197960265728+int(m[1])) if m else 'session:'+str(uid)
 if uid not in sessions:
  sessions[uid]={'userid':uid,'entity':slot,'name':name,'networkId':net,'identity':identity,'startTick':0 if not sessions or t==16970 else t,'observedTick':t,'endTick':None,'teams':[]}
  changes.append((sessions[uid]['startTick'],slot,uid))
events=json.load((p/'native-decoded-events.json').open())['events']
for e in events:
 f=e['fields'];uid=f.get('userid')
 if uid in sessions:
  s=sessions[uid]
  if e['event']=='player_disconnect':s['endTick']=e['tick'];s['disconnectReason']=f['reason']
  if e['event']=='player_team':
   s['teams'].append({'tick':e['tick'],'messageIndex':e['messageIndex'],'team':f['team'],'source':'event','oldTeam':f['oldteam']})
d=json.load((p/'native-match.json').open())
# Initial signon entity records precede gameplay despite their absolute server tick.
# Use team property observations as supplemental evidence, not final scoreboard.
seen={}
for r in d['records']:
 if r['kind']!='entityUpdate' or r['class']!='DT_CSPlayer':continue
 slot=r['entity'];t=r['tick']
 if slot not in seen:seen[slot]=True;t=0
 candidates=[s for s in sessions.values() if s['entity']==slot and s['startTick']<=t and (s['endTick'] is None or t<s['endTick'])]
 if len(candidates)!=1:continue
 s=candidates[0]
 for prop in r['properties']:
  if prop['name']=='DT_BaseEntity.m_iTeamNum':
   v=prop['value']
   if v in (1,2,3):s.setdefault('propertyTeams',[]).append({'tick':t,'team':v,'source':'property'})
for s in sessions.values():
 s['propertyTeams']=sorted(s.get('propertyTeams',[]),key=lambda x:x['tick'])
 # initial team evidence from first property, or oldteam from first event if no property
def team(s,t,messageIndex=999999):
 ev=[x for x in s['teams'] if (x['tick'],x['messageIndex'])<=(t,messageIndex)]
 if ev:return ev[-1]['team']
 props=[x for x in s['propertyTeams'] if x['tick']<=t]
 if props:return props[-1]['team']
 if s['teams'] and s['teams'][0]['oldTeam'] in (2,3):return s['teams'][0]['oldTeam']
 return None
kills=[]
for e in events:
 if e['event']!='player_death':continue
 f=e['fields'];t=e['tick'];a=sessions.get(f['attacker']);v=sessions.get(f['userid'])
 at=team(a,t,e['messageIndex']) if a else None;vt=team(v,t,e['messageIndex']) if v else None
 kind='suicide' if f['attacker']==f['userid'] else 'teamkill' if at==vt and at in (2,3) else 'enemy' if {at,vt}=={2,3} else 'unknown'
 kills.append({'tick':t,'attacker':a['name'] if a else None,'attackerId':f['attacker'],'victim':v['name'] if v else None,'victimId':f['userid'],'attackerTeam':at,'victimTeam':vt,'classification':kind,'weapon':f['weapon']})
out={'sessions':list(sessions.values()),'kills':kills}
(p/'resolved-identities.json').write_text(json.dumps(out,indent=2))
print('sessions',len(sessions),'identities',len(set(s['identity'] for s in sessions.values())))
print('initial teams',[(s['userid'],s['name'],team(s,s['startTick']),s['propertyTeams'][:1],s['teams'][:1]) for s in sessions.values()])
print('kills',collections.Counter(k['classification'] for k in kills))
print('human kills',*[k for k in kills if k['attackerId'] in (3,16)],sep='\n')
