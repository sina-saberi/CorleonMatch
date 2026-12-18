"""Independent source-event/native-log reconciliation, without application calculators."""
import collections
from fractions import Fraction
import json
import math
import pathlib
import re
import struct
import sys
sys.dont_write_bytecode = True
import importlib.util
spec = importlib.util.spec_from_file_location('raw_decoder', pathlib.Path(__file__).with_name('analyze-flash-evidence.py'))
raw = importlib.util.module_from_spec(spec)
spec.loader.exec_module(raw)


report = json.loads(pathlib.Path(sys.argv[1]).read_text(encoding='utf-8-sig'))
root = pathlib.Path(sys.argv[2])
index = json.loads((root/'evidence-index.json').read_text(encoding='utf-8-sig'))
combined = collections.defaultdict(collections.Counter)
weapons = collections.Counter()
headshots = collections.Counter()
clutch_wins = collections.Counter()
best_clutch = collections.Counter()
team_totals = collections.defaultdict(collections.Counter)
map_checks = []

def check(actual, expected, label):
    if expected is None:
        assert actual is None, label
    else:
        assert actual is not None and math.isclose(float(actual), float(expected), abs_tol=1e-12), (label,actual,str(expected))

for game in report['maps']:
    directory = root/game['name']
    manifest = json.loads((directory/'manifest.json').read_text())
    switch = manifest['detail']['configuration']['switchAfter']
    map_index = manifest['state']['mapIndex']
    frozen = {p['userId']:p for p in game['players']}
    captured_roster = {p['userId']:p['team'] for p in manifest['detail']['roster']}
    assert all(captured_roster.get(uid)==p['team'] for uid,p in frozen.items()), 'captured frozen team membership'
    teams = {uid:p['team'] for uid,p in frozen.items()}
    records = json.loads((directory/'native.json').read_text())['records']
    schema, events, slots = {}, [], {}
    for r in records:
        if r['kind']=='identitySnapshot' and r.get('hasUserData'):
            data=bytes.fromhex(r['hex'])
            assert len(data)==132
            slots[r['slot']+1]=struct.unpack_from('<I',data,32)[0]
        if r['kind'] not in ('eventSchema','gameEvent'):continue
        reader=raw.Reader(r)
        if r['kind']=='eventSchema':
            for _ in range(r['eventCount']):
                identifier=reader.read(9);name=reader.string();fields=[]
                while (kind:=reader.read(3)):fields.append((kind,reader.string()))
                schema[identifier]=(name,fields)
        else:
            name,fields=schema[reader.read(9)]
            values={name:reader.value(kind) for kind,name in fields}
            assert reader.position==reader.length
            events.append((r['tick'],name,values))
    sessions={}
    logs=[pathlib.Path(x['Path']).read_text() for x in index if x['Map']==game['name'] and x['Role']==4]
    for text in logs:
        for app,uid in re.findall(r'CORLEON_ID run=\S+ app=(\S+) userid=(\d+)',text):sessions[int(uid)]=app
    active={uid:sessions[uid] for uid in slots.values() if uid in sessions}
    assert set(active.values())==set(frozen), ('frozen identities',game['name'])
    rounds=[];current=None
    for tick,name,values in events:
        if name=='round_start':current=[]
        elif name=='round_end':
            if current is not None and values['winner'] in (2,3) and values['reason'] not in (9,15):rounds.append((current,values['winner']))
            current=None
        elif current is not None:current.append((tick,name,values))
    assert len(rounds)==game['alphaScore']+game['bravoScore']
    # Independently parse original server text; health is a per-round remaining-HP ledger.
    attack=re.compile(r'"[^"<]+<(\d+)><[^>]*><([^>]*)>" attacked "[^"<]+<(\d+)><[^>]*><([^>]*)>" with "([^"\n]+)" \(damage "(\d+)"\) \(damage_armor "\d+"\) \(health "(\d+)"\)')
    kill=re.compile(r'"[^"<]+<(\d+)><[^>]*><[^>]*>" killed "[^"<]+<(\d+)><[^>]*><[^>]*>" with "([^"\n]+)"')
    native=[];ledger=[];live=False;ended=False;health={}
    for text in logs:
        for line in text.splitlines():
            phase=re.search(r'CORLEON run=\S+ map=(\d+) seq=\d+ phase=(\S+)',line)
            if phase and int(phase[1])==map_index:live=phase[2]=='Live'
            if 'World triggered "Round_Start"' in line:ledger=[];health={};ended=False
            if 'World triggered "Round_End"' in line:ended=True
            marker=re.search(r'CORLEON_ROUND run=\S+ map=(\d+) seq=(\d+) alpha=(\d+) bravo=(\d+)',line)
            if marker and int(marker[1])==map_index:
                if native and native[-1][0]==int(marker[2]):assert native[-1][1]==ledger
                else:native.append((int(marker[2]),ledger[:]))
                ledger=[]
            if not live or ended:continue
            hit=attack.search(line)
            if hit:
                a,v=int(hit[1]),int(hit[3]);damage,left=int(hit[6]),int(hit[7]);before=health.get(v,100)
                assert left==max(0,before-damage), ('health ledger',game['name'],v)
                ledger.append(('damage',a,v,hit[5],before-left));health[v]=left
            death=kill.search(line)
            if death:ledger.append(('death',int(death[1]),int(death[2]),death[3],'(headshot)' in line))
            plant=re.search(r'"[^"<]+<(\d+)><[^>]*><[^>]*>" triggered "Planted_The_Bomb"',line)
            if plant:ledger.append(('plant',int(plant[1])))
    assert len(native)==len(rounds), ('native round count',game['name'],len(native),len(rounds))
    totals=collections.defaultdict(collections.Counter);streak=collections.Counter();best=collections.Counter()
    for number,((observations,winner),(_,server)) in enumerate(zip(rounds,native)):
        deaths=[e for _,name,e in observations if name=='player_death']
        demo_keys=[(e['attacker'],e['userid'],e['weapon'],e['headshot']) for e in deaths]
        server_keys=[tuple(e[1:]) for e in server if e[0]=='death']
        assert demo_keys==server_keys, ('ordered deaths',game['name'],number)
        ct='Alpha' if number<switch else 'Bravo';winning=ct if winner==3 else ('Bravo' if ct=='Alpha' else 'Alpha')
        team_totals[winning]['rounds']+=1
        team_totals[winning]['ctSide' if winner==3 else 'tSide']+=1
        if number in (0,switch):team_totals[winning]['pistolRounds']+=1
        contributions=collections.defaultdict(collections.Counter)
        for event in server:
            if event[0]=='damage':
                _,a,v,weapon,hp=event;a=sessions[a];v=sessions[v]
                if a!=v and teams[a]!=teams[v]:
                    totals[a]['damage']+=hp;contributions[v][a]+=hp
                    if weapon=='hegrenade':totals[a]['he']+=hp
            if event[0]=='death':
                _,a,v,weapon,hs=event;a=sessions[a];v=sessions[v]
                if a!=v and teams[a]!=teams[v]:
                    for contributor,hp in contributions[v].items():
                        if contributor!=a and hp>=40:totals[contributor]['assists']+=1
                contributions.pop(v,None)
        alive=set(frozen);candidates={}
        def observe():
            for team in ('Alpha','Bravo'):
                own=[p for p in alive if teams[p]==team];enemy=sum(teams[p]!=team for p in alive)
                if len(own)==1 and enemy:candidates.setdefault(own[0],enemy)
        observe()
        for event in deaths:
            victim=active[event['userid']];attacker=active.get(event['attacker']);totals[victim]['deaths']+=1
            if attacker and attacker!=victim and teams[attacker]!=teams[victim]:
                totals[attacker]['kills']+=1;totals[attacker]['headshots']+=int(event['headshot'])
                weapons[event['weapon']]+=1;headshots[event['weapon']]+=int(event['headshot'])
                streak[attacker]+=1;best[attacker]=max(best[attacker],streak[attacker])
            streak[victim]=0;alive.remove(victim);observe()
        for player in alive:totals[player]['survived']+=1
        for player,difficulty in candidates.items():
            if teams[player]==winning and player in alive:
                clutch_wins[player]+=1;best_clutch[player]=max(best_clutch[player],difficulty);team_totals[winning]['clutches']+=1
        plants=[active[e['userid']] for _,name,e in observations if name=='bomb_planted']
        assert plants==[sessions[e[1]] for e in server if e[0]=='plant']
        for player in plants:team_totals[teams[player]]['plants']+=1
    for uid in frozen:
        for field in ('kills','deaths','headshots','damage','assists','survived','he'):combined[uid][field]+=totals[uid][field]
        combined[uid]['rounds']+=len(rounds);combined[uid]['streak']=max(combined[uid]['streak'],best[uid])
        team_totals[teams[uid]]['kills']+=totals[uid]['kills'];team_totals[teams[uid]]['utilityDamage']+=totals[uid]['he']
        expected=frozen[uid]
        for source,key in [('kills','kills'),('deaths','deaths'),('headshots','headshots'),('assists','assists'),('damage','effectiveEnemyDamage')]:check(expected[key],totals[uid][source],f'{uid} {source}')
    assert all(not u['official'] for u in game['statistics']['utility'] if u['durationParameter'] and u['durationParameter']>0), 'known post-match flashes must be excluded'
    map_checks.append({'map':game['name'],'officialRounds':len(rounds),'deaths':sum(t['deaths'] for t in totals.values()),'nativeDamage':sum(t['damage'] for t in totals.values())})

ratings={}
for player in report['statistics']['players']:
    uid=player['userId'];p=combined[uid];r=p['rounds']
    rating=Fraction(40,100)*Fraction(p['kills'],r)/Fraction(70,100)+Fraction(30,100)*Fraction(p['damage'],r)/75+Fraction(20,100)*Fraction(p['survived'],r)/Fraction(35,100)+Fraction(10,100)*Fraction(p['assists'],r)/Fraction(15,100)
    ratings[uid]=rating
    for key,value in {'kills':p['kills'],'deaths':p['deaths'],'assists':p['assists'],'adr':Fraction(p['damage'],r),'rating':rating,'longestStreak':p['streak'],'heDamage':p['he'],'clutchWins':clutch_wins[uid],'bestClutch':best_clutch[uid]}.items():check(player['metrics'][key]['value'],value,uid+' '+key)
    assert player['metrics']['accuracy']['status']=='NotRecorded'
for team in report['statistics']['teams']:
    for key,metric in team['metrics'].items():check(metric['value'],team_totals[team['team']][key],team['team']+' '+key)
expected_weapons=sorted(weapons,key=lambda w:(-weapons[w],w))[:5]
assert [w['weapon'] for w in report['statistics']['weapons']]==expected_weapons
for row in report['statistics']['weapons']:
    w=row['weapon'];check(row['kills']['value'],weapons[w],w);check(row['headshots']['value'],headshots[w],w+' HS');check(row['share']['value'],Fraction(weapons[w],sum(weapons.values())),w+' share')
mvp=next(a for a in report['statistics']['awards'] if a['key']=='mvp')
assert {w['userId'] for w in mvp['winners']}=={u for u,v in ratings.items() if v==max(ratings.values())}
print(json.dumps({'status':'PASS','maps':map_checks,'playersReconciled':len(combined),'enemyKills':sum(weapons.values()),'weaponSelection':expected_weapons,'teamTotals':{k:dict(v) for k,v in team_totals.items()},'mvp':[w['name'] for w in mvp['winners']],'checks':'Original ordered demo deaths, native health/damage/assists, clutches, survival, streaks, plants, side/pistol totals, rational rating and weapon shares'},indent=2))
