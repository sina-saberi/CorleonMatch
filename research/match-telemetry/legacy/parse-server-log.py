import argparse,collections,datetime,json,pathlib,re
ap=argparse.ArgumentParser()
ap.add_argument('log',type=pathlib.Path)
ap.add_argument('output',type=pathlib.Path)
args=ap.parse_args()
prefix=re.compile(r'^L (\d{2}/\d{2}/\d{4} - \d{2}:\d{2}:\d{2}): (.*)$')
player=r'"([^"]*)<(\d+)><([^>]*)><([^>]*)>"'
attack=re.compile(player+r' attacked '+player+r' with "([^"]+)"(.*)$')
kill=re.compile(player+r' killed '+player+r' with "([^"]+)"(.*)$')
fields=re.compile(r'\((\w+) "([^"]*)"\)')
def person(g):return dict(name=g[0],userid=int(g[1]),networkId=g[2],team=g[3])
events=[];unknown=[];rounds=[];active=None;health={};counts=collections.Counter()
for line_no,line in enumerate(args.log.read_text(encoding='utf-8',errors='replace').splitlines(),1):
 m=prefix.match(line)
 if not m:continue
 stamp=datetime.datetime.strptime(m[1],'%m/%d/%Y - %H:%M:%S').isoformat()
 body=m[2];e={'line':line_no,'serverLocalTime':stamp,'round':active,'raw':body}
 if body=='World triggered "Round_Start"':
  active=len(rounds)+1;health.clear();rounds.append({'number':active,'startLine':line_no,'endLine':None});e.update(kind='roundStart',round=active)
 elif body=='World triggered "Round_End"':
  e['kind']='roundEnd'
  if active:rounds[active-1]['endLine']=line_no
  active=None
 elif body=='World triggered "Game_Commencing"':
  e['kind']='gameCommencing';active=None;health.clear()
 elif (m:=attack.fullmatch(body)):
  a=person(m.groups()[:4]);v=person(m.groups()[4:8]);f=dict(fields.findall(m[10]))
  if not {'damage','damage_armor','health','armor','hitgroup'}<=f.keys():unknown.append(e);continue
  dmg,armor,h,ar=(int(f[k]) for k in ('damage','damage_armor','health','armor'))
  prev=health.get(v['userid']);effective=None
  if h>0 and dmg>=0:effective=dmg
  elif h==0 and prev is not None and 0<prev<=dmg:effective=prev
  health[v['userid']]=h
  e.update(kind='attack',attacker=a,victim=v,weapon=m[9],damage=dmg,armorDamage=armor,healthAfter=h,armorAfter=ar,hitgroup=f['hitgroup'],effectiveHealthDamage=effective,relationship='self' if a['userid']==v['userid'] else 'friendly' if a['team']==v['team'] and a['team'] in ('CT','TERRORIST') else 'enemy' if {a['team'],v['team']}=={'CT','TERRORIST'} else 'unknown')
 elif (m:=kill.fullmatch(body)):
  e.update(kind='kill',attacker=person(m.groups()[:4]),victim=person(m.groups()[4:8]),weapon=m[9],headshot='(headshot)' in m[10])
 elif ' attacked ' in body or ' killed ' in body:
  unknown.append(e);continue
 elif body.startswith('Team ') and ' triggered ' in body:e['kind']='teamResult'
 elif (m:=re.match(player+r' triggered "([^"]+)"',body)):
  e.update(kind='playerTrigger',player=person(m.groups()[:4]),trigger=m[5])
 else:continue
 events.append(e);counts[e['kind']]+=1
out={'schemaVersion':1,'source':args.log.name,'events':events,'rounds':rounds,'diagnostics':{'counts':dict(counts),'unparsedCombat':unknown,'timestampPrecision':'second','timezone':'server local (offset not provided)','effectiveDamagePolicy':'nonfatal raw damage or fatal previous observed HP; unknown first-hit lethal; provisional'}}
args.output.write_text(json.dumps(out,indent=2,ensure_ascii=False),encoding='utf-8')
print(out['diagnostics']['counts']);print('unparsed combat',len(unknown));print('known effective',sum(e.get('effectiveHealthDamage') is not None for e in events if e['kind']=='attack'));print('relationships',collections.Counter(e['relationship'] for e in events if e['kind']=='attack'))
