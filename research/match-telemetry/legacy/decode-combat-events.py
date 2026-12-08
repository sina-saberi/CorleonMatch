import json,struct,collections,pathlib
p=pathlib.Path(__file__).parent
class Reader:
 def __init__(self,r):
  self.b=int.from_bytes(bytes.fromhex(r['hex']),'little');self.n=r['bitLength'];self.pos=0
 def read(self,n):
  if self.pos+n>self.n:raise ValueError('overflow')
  v=(self.b>>self.pos)&((1<<n)-1);self.pos+=n;return v
 def string(self):
  b=bytearray()
  while (v:=self.read(8)):b.append(v)
  return b.decode('utf-8',errors='replace')
 def value(self,t):
  if t==1:return self.string()
  if t==2:return struct.unpack('<f',struct.pack('<I',self.read(32)))[0]
  if t in (3,4):
   n={3:32,4:16}[t];v=self.read(n);return v-(1<<n) if v>>(n-1) else v
  if t==5:return self.read(8)
  if t==6:return bool(self.read(1))
  if t==7:return str(self.read(64))
  raise ValueError('unknown type '+str(t))
d=json.load((p/'combat-native.json').open(encoding='utf-8'))
schema={};events=[];errors=[]
for r in d['records']:
 if r['kind']=='eventSchema':
  b=Reader(r)
  for _ in range(r['eventCount']):
   i=b.read(9);name=b.string();fields=[]
   while (t:=b.read(3)):fields.append((t,b.string()))
   schema[i]=(name,fields)
  print('Schema',len(schema),'remaining bits',b.n-b.pos)
 elif r['kind']=='gameEvent':
  b=Reader(r)
  try:
   i=b.read(9);name,fields=schema[i];v={k:b.value(t) for t,k in fields}
   if b.pos!=b.n:raise ValueError('remaining bits '+str(b.n-b.pos))
   events.append({'tick':r['tick'],'messageIndex':r['messageIndex'],'eventId':i,'event':name,'fields':v})
  except Exception as e:errors.append({'tick':r['tick'],'error':str(e),'raw':r})
out={'schemaVersion':1,'eventSchema':schema,'events':events,'errors':errors}
(p/'combat-decoded-events.json').write_text(json.dumps(out,indent=2,allow_nan=False),encoding='utf-8')
print('Decoded',len(events),'errors',len(errors));print(collections.Counter(e['event'] for e in events));print('ERRORS',errors[:3])
for n in sorted(set(e['event'] for e in events)):
 print(n,next(e for e in events if e['event']==n))
