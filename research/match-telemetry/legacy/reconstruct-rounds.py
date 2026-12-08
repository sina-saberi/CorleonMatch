import json,pathlib,collections
p=pathlib.Path(__file__).parent
events=json.load((p/'native-decoded-events.json').open())['events']
identity=json.load((p/'resolved-identities.json').open())
sessions={s['userid']:s for s in identity['sessions']}
header=next(r for r in json.load((p/'native-match.json').open())['records'] if r['kind']=='header')
tickInterval=header['duration']/header['ticks']
kills=iter(identity['kills'])
rounds=[];markers=[];outside=[];active=None;epoch=1
def close(r,e,status):
 r.update(endTick=e['tick'],endMessageIndex=e['messageIndex'],status=status,durationSeconds=round((e['tick']-r['startTick'])*tickInterval,3))
for e in events:
 n=e['event'];f=e['fields'];t=e['tick']
 if n=='round_start':
  if active:close(active,e,'superseded')
  active={'number':len(rounds)+1,'epoch':epoch,'startTick':t,'startMessageIndex':e['messageIndex'],'events':[],'kills':[],'status':'open'}
  rounds.append(active)
 elif n=='round_end':
  if f['reason']==15:
   markers.append(e)
   if active:close(active,e,'restart');active['endEvent']=e;active=None
   epoch+=1
  elif active:
   close(active,e,'draw' if f['reason']==9 else 'completed')
   active.update(winner=f['winner'],reason=f['reason'],message=f['message'],endEvent=e)
   if f['reason']==9 and any(x['event']=='player_disconnect' for x in active['events'] if x['tick']==t):active['status']='interrupted_draw'
   active=None
  else:outside.append(e)
 elif n in ('player_death','bomb_planted','bomb_defused','player_team','player_disconnect'):
  k=next(kills) if n=='player_death' else None
  if active:
   active['events'].append(e)
   if k:active['kills'].append(k)
  else:outside.append(dict(e,classification=k))
if active:
 close(active,{'tick':header['ticks'],'messageIndex':None},'incomplete')
 active['endBoundary']='recordingEnd'
for r in rounds:
 r['counts']=dict(collections.Counter(k['classification'] for k in r['kills']))
 r['plants']=sum(e['event']=='bomb_planted' for e in r['events'])
 r['defuses']=sum(e['event']=='bomb_defused' for e in r['events'])
 r['participants']=[]
 for s in sessions.values():
  if s['name']=='SourceTV':continue
  if s['startTick']>r['endTick'] or (s['endTick'] is not None and s['endTick']<r['startTick']):continue
  ev=[x for x in s['teams'] if x['tick']<=r['startTick']]
  prop=[x for x in s['propertyTeams'] if x['tick']<=r['startTick']]
  team=ev[-1]['team'] if ev else prop[-1]['team'] if prop else None
  r['participants'].append({'userid':s['userid'],'identity':s['identity'],'name':s['name'],'teamAtStart':team,'joinedDuringRound':s['startTick']>r['startTick'],'teamChanges':[x for x in s['teams'] if r['startTick']<=x['tick']<=r['endTick']]})
assert len(rounds)==sum(e['event']=='round_start' for e in events)
assert sum(len(r['kills']) for r in rounds)+sum(e['event']=='player_death' for e in outside)==len(identity['kills'])
assert len(markers)+sum('endEvent' in r and r['status']!='restart' for r in rounds)+sum(e['event']=='round_end' for e in outside)==sum(e['event']=='round_end' for e in events)
out={'rounds':rounds,'restartMarkers':markers,'outsideRoundEvents':outside,'diagnostics':{'roundStatuses':dict(collections.Counter(r['status'] for r in rounds)),'competitiveEligibility':'not established: recording has no authoritative tournament phase markers'}}
(p/'reconstructed-rounds.json').write_text(json.dumps(out,indent=2))
print(out['diagnostics']);print('outside',collections.Counter(e['event'] for e in outside))
for r in rounds:print(r['number'],r['epoch'],r['startTick'],r['endTick'],r['status'],r.get('winner'),r.get('reason'),r['counts'],r['plants'],r['defuses'])
print('restarts',[e['tick'] for e in markers])
