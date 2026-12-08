import re,collections,json,pathlib
p=pathlib.Path(__file__).parent
counts=collections.Counter(); classes=collections.Counter(); nets=collections.Counter(); player=collections.Counter(); histories=collections.defaultdict(list); values=collections.defaultdict(set); byclass=collections.defaultdict(collections.Counter)
tick=None; eid=None; cls=None; slots={}; transitions=collections.defaultdict(list)
interesting=re.compile(r'Account|Health|Armor|Helmet|Ammo|MyWeapons|Clip|Flash|Velocity|Money|Purchase|Damage|TeamNum|ActiveWeapon|Flags|Duck|Defus|Bomb|BuyZone|Reload|ShotsFired|SimulationTime|Origin|EyeAngles|LifeState|Observer|Owner|Thrower',re.I)
with (p/'controlled-demogobbler.txt').open(encoding='utf-8',errors='replace') as f:
 for line in f:
  if m:=re.match(r'(?:Packet|Signon): Tick (-?\d+)',line):
   tick=int(m[1]); eid=None; cls=None
  elif m:=re.match(r'\[\d+\] Entity (\d+), update: (.*?), props (\d+)',line):
   eid=int(m[1]); cls=slots.get(eid)
  elif m:=re.match(r'Handle (\d+), datatable (\d+): (.*)',line):
   cls=m[3].strip(); slots[eid]=cls; classes[cls]+=1
   if eid is not None and eid<=6: transitions[eid].append([tick,cls,m[1]])
  elif m:=re.match(r'\s+\[\d+\] (.+?) = (.*)',line):
   key=m[1]; v=m[2].strip(); counts[key]+=1
   if cls: byclass[cls][key]+=1
   if eid==2 and interesting.search(key):
    player[key]+=1
    if len(histories[key])<100000: histories[key].append([tick,v])
    if len(values[key])<10000: values[key].add(v)
  elif m:=re.match(r'\s+(svc_\w+|net_\w+)(?:\s|$)',line): nets[m[1]]+=1
out={'counts':dict(counts),'classes':dict(classes),'nets':dict(nets),'player_counts':dict(player),'histories':dict(histories),'byclass':{k:dict(v) for k,v in byclass.items()},'slot_transitions':dict(transitions)}
(p/'controlled-dg-inventory.json').write_text(json.dumps(out,indent=2),encoding='utf-8')
print('UNIQUE PROPERTIES',len(counts),'CLASSES',len(classes))
print('NETWORK',dict(nets))
print('CLASSES',dict(classes))
print('PLAYER INTERESTING',dict(player))
print('ALL MATCHING PROPERTIES',[(k,n) for k,n in counts.items() if interesting.search(k)])
for k in player:
 if re.search('Account|Health|Armor|Helmet|TeamNum|Flash|Flags|Duck|Defus|ShotsFired',k,re.I):
  print('PLAYER',k,'updates',player[k],'unique',len(values[k]),'first',histories[k][:12],'last',histories[k][-5:])
print('PROJECTILES',[(k,dict(v)) for k,v in byclass.items() if re.search('Projectile|PlantedC4',k,re.I)])
