"""Read-only RPT-04 source audit. No game, database or capture changes.

Run from the repository root: python research/audit-tactical-map.py
Local installations are candidates, never certified historical map versions.
"""
import argparse
import hashlib
import io
import json
import math
import pathlib
import re
import struct
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
GAME = pathlib.Path('E:/SteamLibrary/steamapps/common/Counter-Strike Source/cstrike')
SERVER = ROOT / 'artifacts/shutdown-isolation-20261220/server/cstrike'
MAPS = ['de_dust2', 'de_inferno', 'de_mirage', 'de_nuke', 'de_train',
        'de_aztec', 'de_cache', 'de_overpass', 'aim_warmup']


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def vpk_entries(path):
    """Valve VPK directory tree; read only requested entries, including preload."""
    data = path.read_bytes()
    signature, version, tree_size = struct.unpack_from('<III', data)
    assert signature == 0x55AA1234 and version in (1, 2)
    header = 12 if version == 1 else 28
    at = header

    def string():
        nonlocal at
        end = data.index(b'\0', at)
        value = data[at:end].decode('utf-8')
        at = end + 1
        return value

    result = {}
    while ext := string():
        while folder := string():
            while name := string():
                _, preload_size, archive, offset, length, terminator = struct.unpack_from('<IHHIIH', data, at)
                assert terminator == 0xFFFF
                at += 18
                preload = data[at:at + preload_size]
                at += preload_size
                key = f'{folder}/{name}.{ext}'
                if key.startswith(('resource/overviews/', 'materials/overviews/')):
                    if archive == 0x7FFF:
                        payload = data[header + tree_size + offset:header + tree_size + offset + length]
                    else:
                        with path.with_name(path.name.replace('_dir.vpk', f'_{archive:03d}.vpk')).open('rb') as stream:
                            stream.seek(offset)
                            payload = stream.read(length)
                    result[key] = preload + payload
    return result


def map_inventory():
    entries = vpk_entries(GAME / 'cstrike_pak_dir.vpk')
    result = []
    for name in MAPS:
        text = entries.get(f'resource/overviews/{name}.txt', b'').decode('utf-8', errors='replace')
        textures = {}
        for suffix in ['', '_radar']:
            key = f'materials/overviews/{name}{suffix}.vtf'
            if texture := entries.get(key):
                assert texture[:4] == b'VTF\0'
                textures[key] = dict(dimensions=struct.unpack_from('<HH', texture, 16),
                                     sha256=hashlib.sha256(texture).hexdigest())
        candidates = {}
        embedded = {}
        for label, base in [('steam', GAME), ('isolatedServer', SERVER)]:
            path = base / f'maps/{name}.bsp'
            if path.exists():
                candidates[label] = sha(path)
                with path.open('rb') as stream:
                    assert stream.read(4) == b'VBSP'
                    stream.seek(8 + 40 * 16)  # LUMP_PAKFILE
                    offset, length = struct.unpack('<ii', stream.read(8))
                    if length:
                        stream.seek(offset)
                        with zipfile.ZipFile(io.BytesIO(stream.read(length))) as pak:
                            embedded[label] = [p for p in pak.namelist() if 'overviews/' in p.lower()]
        result.append(dict(map=name, overview=text, textures=textures,
                           bspCandidates=candidates, embeddedOverviewFiles=embedded))
    return result


def capture_inventory():
    result = []
    for folder in [ROOT / 'artifacts/flash-evidence', ROOT / 'artifacts/fresh-validation-20261219/first-evidence']:
        for name in ['de_dust2', 'de_inferno']:
            base = folder / name
            manifest_path = base / 'manifest.json'
            if not manifest_path.exists():
                continue
            manifest = json.loads(manifest_path.read_text(encoding='utf-8-sig'))
            run, index = manifest['runId'], manifest['state']['mapIndex']
            rows, conflicts = {}, 0
            for path in sorted(base.glob('*.log')):
                for line in path.read_text(encoding='utf-8', errors='replace').splitlines():
                    if 'CMCAP ' not in line:
                        continue
                    raw = line.split('CMCAP ', 1)[1]
                    row = dict(token.split('=', 1) for token in raw.split() if '=' in token)
                    if row.get('run') != run or row.get('map') != str(index):
                        continue
                    seq = int(row['seq'])
                    if seq in rows and rows[seq] != row:
                        conflicts += 1
                    rows[seq] = row
            ordered = sorted(rows.items())
            deaths = [r for _, r in ordered if r.get('kind') == 'player_death' and r.get('phase') == 'Live'
                      and r.get('team') in ('2', '3') and r.get('attackerTeam') in ('2', '3')
                      and r['team'] != r['attackerTeam']]
            first = {}
            for row in deaths:
                first.setdefault(row['round'], row)
            def valid_positions(row):
                try:
                    return all(math.isfinite(value := float(row[key])) and abs(value) <= 32768
                               for key in ['kx', 'ky', 'kz', 'dx', 'dy', 'dz'])
                except (KeyError, ValueError):
                    return False
            result.append(dict(source=str(base.relative_to(ROOT)), run=run, map=name, mapIndex=index,
                               structuredRows=len(rows), conflictingRows=conflicts,
                               sequenceGaps=(ordered[-1][0] - ordered[0][0] + 1 - len(rows)) if ordered else None,
                               boundaryKinds=[ordered[0][1]['kind'], ordered[-1][1]['kind']] if ordered else [],
                               capturedLiveEnemyDeaths=len(deaths),
                               liveEnemyDeathsWithFiniteBoundedPositions=sum(map(valid_positions, deaths)),
                               candidateOpeningEvents=list(first.values()),
                               manifestMapVersionKeys=sorted(set(re.findall(r'"([^"\n]*(?:checksum|crc|maphash|mapversion)[^"\n]*)"\s*:',
                                                                            manifest_path.read_text(), re.I)))))
    return result


def verify_index():
    entries = json.loads((ROOT / 'artifacts/flash-evidence/evidence-index.json').read_text(encoding='utf-8-sig'))
    for entry in entries:
        path = pathlib.Path(entry['Path'])
        assert path.stat().st_size == entry['Bytes'], path
        assert sha(path) == entry['Sha256'].lower(), path
    return len(entries)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--game', type=pathlib.Path, default=GAME, help='CS:S cstrike directory')
    parser.add_argument('--server', type=pathlib.Path, default=SERVER, help='candidate server cstrike directory')
    args = parser.parse_args()
    GAME, SERVER = args.game, args.server
    print(json.dumps(dict(indexedArtifactsHashVerified=verify_index(), maps=map_inventory(), captures=capture_inventory(),
                         limits='Read-only inventory. Live phase alone does not certify official eligibility; candidate events require existing reconciliation. No raster/landmark calibration or historical BSP version certification.'), indent=2))
