import json,pathlib,collections,datetime
p=pathlib.Path(__file__).parent
d=json.load((p/'combat-decoded-events.json').open())['events']
l=json.load((p/'parsed-combat-log.json').open())['events']
dk=[(e['fields']['attacker'],e['fields']['userid'],e['fields']['weapon'],e['fields']['headshot'],e['tick']) for e in d if e['event']=='player_death']
lk=[(e['attacker']['userid'],e['victim']['userid'],e['weapon'],e['headshot'],e['serverLocalTime']) for e in l if e['kind']=='kill']
n=0
for a,b in zip(dk,lk):
 if a[:4]!=b[:4]:break
 n+=1
print('kill prefix',n,'demo',len(dk),'log',len(lk),'next',dk[n:n+2],lk[n:n+2])
dr=[e['fields']['message'].lstrip('#') for e in d if e['event']=='round_end' and e['fields']['reason']!=15]
lr=[e['raw'].split(' triggered "')[1].split('"')[0] for e in l if e['kind']=='teamResult']
print('round results',len(dr),len(lr),dr==lr,dr,lr)
print('start counts',sum(e['event']=='round_start' for e in d),sum(e['kind']=='roundStart' for e in l))
print('objective log triggers',collections.Counter(e['trigger'] for e in l if e['kind']=='playerTrigger'))
base=datetime.datetime.fromisoformat(lk[0][4])
offsets=[(datetime.datetime.fromisoformat(b[4])-base).total_seconds()-(a[4]-dk[0][4])*.015 for a,b in zip(dk[:n],lk[:n])]
print('relative timing residual range',min(offsets),max(offsets))
out={'matchedKillPrefix':n,'demoKills':len(dk),'logKills':len(lk),'matchedKills':[{'tick':a[4],'serverLocalTime':b[4],'attacker':a[0],'victim':a[1],'weapon':a[2],'headshot':a[3]} for a,b in zip(dk[:n],lk[:n])],'roundResultsEqual':dr==lr,'demoRoundResults':dr,'logRoundResults':lr,'relativeTimingResidualSeconds':[min(offsets),max(offsets)],'partialCapture':True}
(p/'combat-reconciliation.json').write_text(json.dumps(out,indent=2))
