"""Inventory actual native records without converting observations into shots.

Usage: python -B research/accuracy-evidence/inventory.py native.json [...]
Supports the research-only tempEntities envelope probe as well as production JSON.
"""
import collections
import importlib.util
import json
import pathlib
import sys

reader_path = pathlib.Path(__file__).resolve().parents[1] / 'analyze-flash-evidence.py'
spec = importlib.util.spec_from_file_location('flash_reader', reader_path)
reader_module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(reader_module)
Reader = reader_module.Reader
EVENTS = ('weapon_fire', 'player_hurt', 'bullet_impact', 'weapon_reload', 'player_death')


def inventory(document):
    schemas = {}
    counts = collections.Counter()
    definitions = {}
    errors = []
    props = collections.Counter()
    classes = collections.Counter()
    messages = collections.Counter()
    temp_messages = temp_entries = 0
    for ordinal, record in enumerate(document['records']):
        kind = record['kind']
        if kind in ('eventSchema', 'gameEvent'):
            try:
                reader = Reader(record)
                if kind == 'eventSchema':
                    for _ in range(record['eventCount']):
                        event_id = reader.read(9)
                        name = reader.string()
                        fields = []
                        while (field_type := reader.read(3)):
                            fields.append((field_type, reader.string()))
                        schemas[event_id] = (name, fields)
                        if name in EVENTS:
                            definitions[name] = fields
                else:
                    name, fields = schemas[reader.read(9)]
                    for field_type, _ in fields:
                        reader.value(field_type)
                    if reader.position != reader.length:
                        raise ValueError('Unread event bits')
                    counts[name] += 1
            except (ValueError, KeyError) as error:
                errors.append({'ordinal': ordinal, 'error': str(error)})
        elif kind == 'entityUpdate':
            classes[record['class']] += 1
            for prop in record['properties']:
                if any(term in prop['name'].lower() for term in ('clip', 'ammo', 'shot', 'attack', 'burst')):
                    props[prop['name']] += 1
        elif kind == 'userMessage':
            messages[record['messageType']] += 1
        elif kind == 'tempEntities':
            temp_messages += 1
            temp_entries += record['entryCount']
    return {
        'captureIntegrity': document.get('captureIntegrity'),
        'eventDecodeErrors': errors,
        'actualEvents': {name: counts[name] for name in EVENTS},
        'totalGameEvents': sum(counts.values()),
        'definitions': definitions,
        'candidatePropertyObservations': dict(sorted(props.items())),
        'userMessageTypes': dict(sorted(messages.items())),
        # Envelope presence is NOT proof of bullet, shooter or hit coverage.
        'tempEntityMessages': temp_messages,
        'tempEntityEntries': temp_entries,
        'accuracyRecovery': 'Unproven' if counts['weapon_fire'] else 'NoRecordedFireEvents',
    }


if __name__ == '__main__':
    results = []
    for argument in sys.argv[1:]:
        path = pathlib.Path(argument)
        results.append({'source': str(path), **inventory(json.loads(path.read_text(encoding='utf-8-sig')))})
    print(json.dumps(results, indent=2, allow_nan=False))
