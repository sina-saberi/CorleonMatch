import collections,json,re,pathlib,sys
def analyze(lines,teams):
    rounds=[]; current=None
    for line in lines:
        kind,*fields=line.split()
        row={k:int(v) if re.fullmatch(r'-?\d+',v) else v for k,v in (f.split('=',1) for f in fields)}
        if kind=='round_start': current=[]
        elif kind=='round_end':
            if current is not None and row['winner'] in (2,3): rounds.append(current)
            current=None
        elif current is not None: current.append((kind,row))
    guns=set('p228 glock scout xm1014 mac10 aug elite fiveseven ump45 sg550 galil famas usp awp mp5navy m249 m3 m4a1 tmp g3sg1 deagle sg552 ak47 p90'.split())
    stats=collections.defaultdict(collections.Counter); diag=collections.Counter()
    for rows in rounds:
        shots=collections.defaultdict(list); hits=set()
        for kind,r in rows:
            if kind=='fire':
                if r['weapon'] not in guns: diag['nonFirearmFire']+=1;continue
                k=(r['uid'],r['weapon'],r['tick']);shots[k].append(r)
                stats[k[:2]]['shots']+=1
        for kind,r in rows:
            if kind!='hurt' or r['weapon'] not in guns:continue
            if r['attacker'] not in teams or r['victim'] not in teams:diag['unknownTeamHits']+=1;continue
            if teams[r['attacker']]==teams[r['victim']]:diag['friendlyOrSelfHits']+=1;continue
            k=(r['attacker'],r['weapon'],r['tick'])
            stats[k[:2]]['enemyDamageEvents']+=1
            if len(shots[k])==1:hits.add(k)
            else:diag['unresolvedEnemyHits']+=1
        for k in hits:stats[k[:2]]['matchedHitShots']+=1
        diag['ambiguousShotKeys']+=sum(len(v)>1 for v in shots.values())
        for kind,r in rows:
            if kind=='death' and r['weapon'] in guns and r['attacker'] in teams and r['victim'] in teams and teams[r['attacker']]!=teams[r['victim']]:
                s=stats[r['attacker'],r['weapon']];s['kills']+=1;s['headshotKills']+=r['headshot']
            if kind=='reload':diag['reloadEvents']+=1
            if kind=='impact':diag['impactEvents']+=1
    return {'completedRounds':len(rounds),'diagnostics':dict(diag),'playersWeapons':[dict(uid=k[0],weapon=k[1],**v) for k,v in sorted(stats.items())]}
if __name__=='__main__':
    p=pathlib.Path(__file__).resolve().parents[1]/'fixtures'/'weapon-events.txt'
    result=analyze(p.read_text().splitlines(),{3:2,4:3,5:3,6:2})
    print(json.dumps(result,indent=2))
