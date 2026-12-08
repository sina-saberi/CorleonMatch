import copy,gzip,importlib.util,json,pathlib,sys
p=pathlib.Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('contract',p/'build-contract.py')
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
root=pathlib.Path(sys.argv[1])
d=m.build(root);m.validate(d)
raw=json.dumps(d,sort_keys=True,separators=(',',':'),allow_nan=False).encode()
assert raw==(root/'movement'/'contract.json').read_bytes()
assert gzip.decompress((root/'movement'/'contract.json.gz').read_bytes())==raw
assert len(d['rounds'])==14 and len(d['players'])==4
assert sum(x['weapons']['shots'] for x in d['playerStats'])==471
assert sum(x['weapons']['matchedHitShots'] for x in d['playerStats'])==131
assert sum(x['combat']['assists'] for x in d['playerStats'])==6
assert sum(x['combat']['adr'] is None for x in d['playerStats'])==1
assert len(d['heatmap'])==990 and len(d['deathLocations'])==35
for mutate in (
 lambda x:x.update(schemaVersion='99'),
 lambda x:x.update(captureId='wrong'),
 lambda x:x['playerStats'][0]['weapons'].update(matchedHitShots=99999),
 lambda x:x['playerStats'][0]['combat'].update(adr=None),
 lambda x:x['rounds'][1].update(startTick=x['rounds'][0]['startTick']),
 lambda x:x.update(economy={'foreignCapture':True}),
):
    bad=copy.deepcopy(d);mutate(bad)
    try:m.validate(bad)
    except AssertionError:continue
    raise AssertionError('Invalid contract accepted')
print('PASS: deterministic rebuild, gzip roundtrip, aggregate invariants, null preservation, six negative tests')
