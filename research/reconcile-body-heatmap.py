"""Independent original-log body ledger; compares every region in application replay output.

Usage: python research/reconcile-body-heatmap.py <evidence-root> <application-output.json>
Does not import application calculators or the existing source reconciliation script.
"""
import collections
import hashlib
import json
import math
import pathlib
import re
import sys


def reconcile(root, replay):
    """Select marked live rounds and recompute capped HP loss from raw native text."""
    index = json.loads((root / 'evidence-index.json').read_text(encoding='utf-8-sig'))
    attack = re.compile(r'"[^"<]+<(\d+)><[^>]*><([^>]*)>" attacked "[^"<]+<(\d+)><[^>]*><([^>]*)>" with "([^"]+)" \(damage "(\d+)"\) \(damage_armor "\d+"\) \(health "(\d+)"\) \(armor "\d+"\) \(hitgroup "([^"]+)"\)')
    mapping = dict(zip(['head', 'chest', 'stomach', 'left arm', 'right arm', 'left leg', 'right leg', 'generic', 'unknown'],
                       ['Head', 'Chest', 'Stomach', 'LeftArm', 'RightArm', 'LeftLeg', 'RightLeg', 'Generic', 'Unknown']))
    summary = []
    checked = 0
    for application in replay:
        name = application['map']
        manifest = json.loads((root / name / 'manifest.json').read_text(encoding='utf-8-sig'))
        run, map_index = manifest['runId'], manifest['state']['mapIndex']
        teams = {p['userId']: p['team'] for p in manifest['detail']['roster']}
        sessions = {}
        logs = []
        for item in index:
            if item['Map'] != name or item['Role'] != 4:
                continue
            data = pathlib.Path(item['Path']).read_bytes()
            assert hashlib.sha256(data).hexdigest() == item['Sha256']
            text = data.decode('utf-8-sig')
            logs.append(text)
            for app, uid in re.findall(r'CORLEON_ID run=' + re.escape(run) + r' app=(\S+) userid=(\d+)', text):
                assert uid not in sessions or sessions[uid] == app
                sessions[uid] = app
        live, ended, health, current, marked = False, False, {}, [], {}
        excluded = collections.Counter()
        for text in logs:
            for line in text.splitlines():
                phase = re.search(r'CORLEON run=(\S+) map=(\d+) seq=\d+ phase=(\S+)', line)
                if phase and phase[1] == run and int(phase[2]) == map_index:
                    live = phase[3] == 'Live'
                if 'World triggered "Round_Start"' in line:
                    health, current, ended = {}, [], False
                if 'World triggered "Round_End"' in line:
                    ended = True
                marker = re.search(r'CORLEON_ROUND run=(\S+) map=(\d+) seq=(\d+) alpha=(\d+) bravo=(\d+)', line)
                if marker and marker[1] == run and int(marker[2]) == map_index:
                    assert ended and live
                    seq = int(marker[3])
                    assert seq not in marked or marked[seq] == current
                    marked[seq] = list(current)
                    current = []
                if not live or ended:
                    continue
                hit = attack.search(line)
                if not hit:
                    assert ' attacked ' not in line, 'Unparsed native attack'
                    continue
                a, at, v, vt, weapon, raw, remaining, group = hit.groups()
                raw, remaining = int(raw), int(remaining)
                before = health.get(v, 100)
                assert remaining == max(0, before - raw), (name, v, 'HP continuity')
                health[v] = remaining
                assert a in sessions and v in sessions
                if a == v:
                    excluded['self'] += 1
                    continue
                if at == vt:
                    excluded['friendly'] += 1
                    continue
                assert {at, vt} == {'CT', 'TERRORIST'}
                assert teams[sessions[a]] != teams[sessions[v]]
                region = mapping.get(group, 'Unsupported')
                current.append((sessions[a], teams[sessions[a]], weapon.removeprefix('weapon_'), region, before - remaining))
        observations = [hit for seq in sorted(marked) for hit in marked[seq]]
        assert len(marked) == application['rounds'] == manifest['state']['alpha'] + manifest['state']['bravo']
        for scope in application['scopes']:
            selected = [h for h in observations if (scope['team'] is None or h[1] == scope['team'])
                        and (scope['player'] is None or h[0] == scope['player'])
                        and (scope['weapon'] is None or h[2] == scope['weapon'])]
            report = scope['report']
            damage = sum(h[4] for h in selected)
            assert report['hitStatus'] == report['damageStatus'] == 'Complete'
            assert report['totalHits'] == len(selected) and report['totalDamage'] == damage
            for row in report['regions']:
                region = [h for h in selected if h[3] == row['region']]
                hp = sum(h[4] for h in region)
                assert row['hits'] == len(region) and row['effectiveEnemyDamage'] == hp
                for actual, expected in [(row['hitPercentage'], len(region) / len(selected) if selected else None),
                                         (row['damagePercentage'], hp / damage if damage else None)]:
                    assert actual is None if expected is None else math.isclose(actual, expected, abs_tol=1e-12)
            checked += 1
        summary.append({'map': name, 'officialRounds': len(marked), 'recordedEnemyHits': len(observations),
                        'effectiveEnemyDamage': sum(h[4] for h in observations),
                        'regions': dict(collections.Counter(h[3] for h in observations))})
    return {'status': 'PASS', 'filteredScopesReconciled': checked, 'maps': summary,
            'limits': 'Offline preserved-source reconciliation; no live capture, browser or visual acceptance.'}


if __name__ == '__main__':
    print(json.dumps(reconcile(pathlib.Path(sys.argv[1]), json.loads(pathlib.Path(sys.argv[2]).read_text())), indent=2))
