"""Convert local CS:S overview textures without altering their pixels or orientation.

Requires Pillow (research tooling only). Defaults match audit-tactical-map.py.
Writes application PNG assets and an ignored calibration/source inventory.
"""
import argparse
import io
import json
import pathlib
import re
import runpy
import struct
import sys
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'artifacts/tactical-map-tools'))
from PIL import Image

audit = runpy.run_path(str(ROOT / 'research/audit-tactical-map.py'))


def image(vtf):
    assert vtf[:4] == b'VTF\0'
    width, height = struct.unpack_from('<HH', vtf, 16)
    fmt = struct.unpack_from('<I', vtf, 52)[0]
    frames = struct.unpack_from('<H', vtf, 24)[0]
    assert frames == 1, 'Animated overviews are not supported'
    if fmt in (13, 14, 15):
        length = max(1, (width + 3) // 4) * max(1, (height + 3) // 4) * (16 if fmt == 15 else 8)
        return Image.frombytes('RGBA', (width, height), vtf[-length:], 'bcn', (3, 'DXT5') if fmt == 15 else (1, 'DXT1'))
    raise ValueError(f'Unsupported VTF image format: {fmt}')


def bsp(path):
    data = path.read_bytes()
    assert data[:4] == b'VBSP'
    def lump(index):
        offset, length = struct.unpack_from('<ii', data, 8 + index * 16)
        return data[offset:offset + length]
    models = lump(14)
    landmarks = []
    for block in re.findall(r'\{([^{}]*)\}', lump(0).decode('utf-8', errors='replace')):
        fields = dict(re.findall(r'"([^"\n]*)"\s*"([^"\n]*)"', block))
        kind = fields.get('classname', '')
        if kind not in ['info_player_terrorist', 'info_player_counterterrorist', 'func_bomb_target', 'info_bomb_target']:
            continue
        if 'origin' in fields:
            position = list(map(float, fields['origin'].split()))
        elif fields.get('model', '').startswith('*'):
            index = int(fields['model'][1:])
            minimum = struct.unpack_from('<fff', models, index * 48)
            maximum = struct.unpack_from('<fff', models, index * 48 + 12)
            position = [(a + b) / 2 for a, b in zip(minimum, maximum)]
        else:
            continue
        landmarks.append(dict(kind=kind, world=position))
    packed = {}
    if payload := lump(40):
        with zipfile.ZipFile(io.BytesIO(payload)) as pak:
            packed = {key: pak.read(key) for key in pak.namelist() if 'overviews/' in key.lower()}
    return landmarks, packed


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--game', type=pathlib.Path, default=audit['GAME'])
    parser.add_argument('--server', type=pathlib.Path, default=audit['SERVER'])
    args = parser.parse_args()
    entries = audit['vpk_entries'](args.game / 'cstrike_pak_dir.vpk')
    output = ROOT / 'src/CorleonMatch.Web/ClientApp/public/tactical-maps'
    output.mkdir(parents=True, exist_ok=True)
    result = []
    for name in ['de_dust2', 'de_inferno', 'de_mirage']:
        path = (args.server if name == 'de_mirage' else args.game) / f'maps/{name}.bsp'
        landmarks, packed = bsp(path)
        source = packed if name == 'de_mirage' else entries
        key = 'de_mirage_csgo_new' if name == 'de_mirage' else name
        text = source[f'resource/overviews/{key}.txt'].decode('utf-8', errors='replace')
        properties = dict(re.findall(r'"([^"\n]+)"\s*"([^"\n]+)"', re.sub(r'//[^\n]*', '', text)))
        material = properties['material']
        vtf = source[f'materials/{material}.vtf']
        raster = image(vtf)
        raster.save(output / f'{name}.png', optimize=True)
        origin = [float(properties['pos_x']), float(properties['pos_y'])]
        scale = float(properties['scale'])
        for landmark in landmarks:
            x, y, _ = landmark['world']
            landmark['pixel'] = [(x - origin[0]) / scale, (origin[1] - y) / scale]
        result.append(dict(id=name, sourceMaterial=material, width=raster.width, height=raster.height,
                           origin=origin, scale=scale, overviewProperties=properties,
                           bspSha256=audit['sha'](path), textureSha256=__import__('hashlib').sha256(vtf).hexdigest(),
                           landmarks=landmarks))
    (ROOT / 'artifacts/tactical-map-calibration.json').write_text(json.dumps(result, indent=2))
    print(json.dumps([{k: v for k, v in entry.items() if k != 'landmarks'} for entry in result], indent=2))
