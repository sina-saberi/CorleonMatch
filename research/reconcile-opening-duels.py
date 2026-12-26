"""Independent comparison of published opening pairs with original CMCAP rows."""
import json
import math
import pathlib
import sys

base = pathlib.Path(sys.argv[1])
reports = json.loads(pathlib.Path(sys.argv[2]).read_text(encoding='utf-8-sig'))
checked = 0
for entry in reports:
    rows = {}
    for path in (base / entry['map']).glob('native-*.log'):
        for line in path.read_text(encoding='utf-8-sig').splitlines():
            if 'CMCAP ' not in line:
                continue
            row = dict(t.split('=', 1) for t in line.split('CMCAP ', 1)[1].split() if '=' in t)
            if row.get('run') == entry['run'] and row.get('map') == str(0 if entry['map'] == 'de_dust2' else 1):
                key = int(row['seq'])
                assert key not in rows or rows[key] == row
                rows[key] = row
    identities = {(r['uid'], r['serial']): r['player'] for r in rows.values() if r['kind'] == 'identity'}
    for event in entry['report']['events']:
        row = rows[event['captureSequence']]
        assert row['kind'] == 'player_death' and row['phase'] == 'Live'
        assert row['team'] != row['attackerTeam'] and row['team'] in ('2', '3') and row['attackerTeam'] in ('2', '3')
        assert identities[(row['attacker'], row['attackerSerial'])] == event['killer']['userId']
        assert identities[(row['uid'], row['serial'])] == event['victim']['userId']
        assert ('CT' if row['attackerTeam'] == '3' else 'T') == event['killer']['side']
        assert ('CT' if row['team'] == '3' else 'T') == event['victim']['side']
        assert int(row['tick']) == event['captureTick'] and row['weapon'].removeprefix('weapon_') == event['weapon']
        for prefix, field in [('k', 'killerPosition'), ('d', 'victimPosition')]:
            for axis in ['x', 'y', 'z']:
                assert math.isclose(float(row[prefix + axis]), event[field][axis], abs_tol=1e-8)
        checked += 1
print(json.dumps(dict(status='PASS', originalOpeningPairsChecked=checked,
                      filteredScopesChecked=sum(e['filtersChecked'] for e in reports),
                      limits='Offline original-source replay/comparison; no live capture, persisted reprocessing or browser acceptance.'), indent=2))
