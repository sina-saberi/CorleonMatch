import collections,json,pathlib
def parse(lines):
    for line in lines:
        kind,*fields=line.split()
        row={}
        for f in fields:
            k,v=f.split('=',1)
            try: v=int(v)
            except ValueError:
                try:v=float(v)
                except ValueError:pass
            row[k]=v
        yield kind,row
def analyze(lines):
    events=list(parse(lines)); rounds=[]; current=None
    for kind,r in events:
        if kind=='round_start':current=[]
        elif kind=='round_end':
            if current is not None and r['winner'] in (2,3):rounds.append(current)
            current=None
        elif current is not None:current.append((kind,r))
    d=collections.Counter(); stats=collections.defaultdict(collections.Counter)
    for rows in rounds:
        throws=[r for k,r in rows if k=='throw']; detonations=[r for k,r in rows if k=='detonate']; spawns=[r for k,r in rows if k=='spawn']
        for t in throws:
            stats[t['uid']]['throws_'+t['weapon']]+=1
            d['throws']+=1
        for s in spawns:
            candidates=[t for t in throws if t['uid']==s['uid'] and t['weapon']+'_projectile'==s['class'] and 0<=s['tick']-t['tick']<=16]
            d['matchedSpawns' if len(candidates)==1 else 'unresolvedSpawns']+=1
        for e in detonations:
            candidates=[s for s in spawns if s['uid']==e['uid'] and s['class'].replace('_projectile','_detonate')==e['event'] and s['tick']<=e['tick'] and not any(k=='destroy' and r['ref']==s['ref'] and r['tick']<e['tick'] for k,r in rows)]
            d['matchedDetonations' if len(candidates)==1 else 'unresolvedDetonations']+=1
        for k,r in rows:
            if k=='he_hurt':
                a=r['attacker'];v=r['victim']
                cat='self' if a==v and a>0 else 'unknown' if r['ateam'] not in (2,3) or r['vteam'] not in (2,3) else 'friendly' if r['ateam']==r['vteam'] else 'enemy'
                stats[a]['he_'+cat+'_reportedDamage']+=r['damage']
                d['he_'+cat+'_reportedDamage']+=r['damage']
            if k=='blind':
                candidates=[e for e in detonations if e['event']=='flashbang_detonate' and e['tick']==r['tick']]
                if len(candidates)!=1:
                    d['unresolvedBlinds']+=1;continue
                a=candidates[0]['uid']; ts=[t for t in throws if t['uid']==a and t['weapon']=='flashbang' and t['tick']<=r['tick']]
                teams={t['team'] for t in ts}
                if len(teams)!=1 or next(iter(teams)) not in (2,3) or r['team'] not in (2,3):
                    d['unresolvedBlinds']+=1;continue
                cat='self' if a==r['victim'] else 'friendly' if next(iter(teams))==r['team'] else 'enemy'
                stats[a]['flash_'+cat+'_count']+=1
                stats[a]['flash_'+cat+'_duration']+=r['duration']
                d['flash_'+cat+'_count']+=1
    return {'completedRounds':len(rounds),'diagnostics':dict(d),'players':{str(k):dict(v) for k,v in stats.items()}}
if __name__=='__main__':
    p=pathlib.Path(__file__).resolve().parents[1]/'fixtures'/'utility-events.txt'
    print(json.dumps(analyze(p.read_text().splitlines()),indent=2))
