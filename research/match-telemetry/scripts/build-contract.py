import json,hashlib,pathlib,sys,collections,gzip
def load(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def digest(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
    return h.hexdigest()
def build(root):
    w=root/'weapons'; m=root/'movement'
    paths={'demo':w/'weapon.dem','nativeLog':w/'native.log','liveEvents':w/'weapon.log','decodedDemo':w/'combat-decoded-events.json','combatAnalysis':w/'combat-analysis.json','weaponAnalysis':w/'weapon-analysis.json','movementAnalysis':m/'analysis.json','identityTable':m/'userinfo.tsv'}
    sources={k:{'sha256':digest(p),'bytes':p.stat().st_size} for k,p in paths.items()}
    capture=sources['demo']['sha256']
    decoded=load(paths['decodedDemo']); combat=load(paths['combatAnalysis']); weapon=load(paths['weaponAnalysis']); move=load(paths['movementAnalysis'])
    ids={}
    for line in paths['identityTable'].read_text(encoding='utf-8-sig').splitlines():
        fields=line.split('\t')
        if len(fields)!=4 or fields[2]!='1':continue
        raw=bytes.fromhex(fields[3])
        if len(raw)<36:continue
        uid=int.from_bytes(raw[32:36],'little');name=raw[:32].split(b'\0')[0].decode('utf-8',errors='replace')
        if name=='SourceTV' or not uid:continue
        entry={'id':str(uid),'displayName':name,'entityIndex':int(fields[1])+1}
        if uid in ids and ids[uid]!=entry:raise ValueError('Ambiguous fixture identity')
        ids[uid]=entry
    if len(ids)!=4:raise ValueError('Unexpected fixture identities')
    names={v['displayName']:k for k,v in ids.items()}
    if len(names)!=len(ids):raise ValueError('Ambiguous combat display names')
    rounds=[];start=None
    for e in decoded['events']:
        if e['event']=='round_start':start=e['tick']
        elif e['event']=='round_end':
            if start is not None and e['fields']['winner'] in (2,3):
                rounds.append({'id':len(rounds)+1,'startTick':start,'endTick':e['tick'],'winnerTeam':e['fields']['winner'],'reason':e['fields']['reason']})
            start=None
    n=len(rounds)
    if n!=len(combat['CompletedRounds']) or n!=weapon['completedRounds'] or n!=move['completedRounds']:raise ValueError('Round count disagreement')
    players=[]
    for c in combat['Players']:
        uid=names[c['Player']]; damage=c['EnemyDamage']
        ws=[x for x in weapon['playersWeapons'] if x['uid']==uid]
        shots=sum(x.get('shots',0) for x in ws);hits=sum(x.get('matchedHitShots',0) for x in ws)
        players.append({'playerId':str(uid),'combat':{'effectiveEnemyDamage':damage,'adr':damage/n if damage is not None and n else None,'assists':c['Assists'],'quality':'estimated' if damage is not None else 'unknown'},'weapons':{'shots':shots,'matchedHitShots':hits,'accuracy':hits/shots if shots else None,'quality':'estimated'},'movement':move['players'].get(str(uid))})
    return {'schemaVersion':'0.1.0','captureId':capture,'scope':'researchFixture','map':'de_dust2','sources':sources,'clocks':{'demo':'demoTick','live':'serverTick','nativeLog':'lineOrder','alignment':'unverified'},'quality':{'recording':'partial','officialEligibility':'unverified','identity':'fixtureOnly','roundAlignment':'countOnly','combat':'estimated','weapons':'estimated','movement':'estimated','economy':'unavailable','utility':'unavailable'},'players':sorted(ids.values(),key=lambda x:x['id']),'rounds':rounds,'playerStats':sorted(players,key=lambda x:x['playerId']),'weaponStats':weapon['playersWeapons'],'deathLocations':move['deathLocations'],'bombPlants':move['bombPlants'],'heatmap':move['heatmap'],'economy':None,'utility':None,'diagnostics':{'weapon':weapon['diagnostics'],'movement':move['diagnostics'],'assistThreshold':combat['Threshold'],'demoEventDecodeErrors':len(decoded['errors'])}}
def validate(d):
    assert d['schemaVersion']=='0.1.0'
    ids={p['id'] for p in d['players']}
    assert len(ids)==len(d['players'])==len(d['playerStats'])
    assert {p['playerId'] for p in d['playerStats']}==ids
    assert d['captureId']==d['sources']['demo']['sha256']
    assert all(r['startTick']<=r['endTick'] for r in d['rounds'])
    assert all(a['endTick']<b['startTick'] for a,b in zip(d['rounds'],d['rounds'][1:]))
    for p in d['playerStats']:
        c=p['combat'];w=p['weapons']
        assert (c['effectiveEnemyDamage'] is None)==(c['adr'] is None)
        assert 0<=w['matchedHitShots']<=w['shots']
        assert w['accuracy'] is None or 0<=w['accuracy']<=1
    assert d['economy'] is None and d['utility'] is None
    assert d['quality']['recording']=='partial'
if __name__=='__main__':
    d=build(pathlib.Path(sys.argv[1]));validate(d)
    raw=json.dumps(d,sort_keys=True,separators=(',',':'),allow_nan=False).encode()
    out=pathlib.Path(sys.argv[2]);out.write_bytes(raw)
    out.with_suffix('.json.gz').write_bytes(gzip.compress(raw,mtime=0))
    print('PASS:',len(d['players']),'players;',len(d['rounds']),'rounds;',len(raw),'JSON bytes;',out.with_suffix('.json.gz').stat().st_size,'gzip bytes')
