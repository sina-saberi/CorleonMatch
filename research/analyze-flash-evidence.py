"""Read-only inventory of native demo records; never infer effects from schemas."""
import collections
import json
import pathlib
import struct
import sys


class Reader:
    def __init__(self, record):
        self.data = int.from_bytes(bytes.fromhex(record['hex']), 'little')
        self.length = record['bitLength']
        self.position = 0

    def read(self, count):
        if self.position + count > self.length:
            raise ValueError('Truncated field')
        value = (self.data >> self.position) & ((1 << count) - 1)
        self.position += count
        return value

    def string(self):
        value = bytearray()
        while (item := self.read(8)):
            value.append(item)
        return value.decode('utf-8', errors='strict')

    def value(self, kind):
        if kind == 1:
            return self.string()
        if kind == 2:
            return struct.unpack('<f', struct.pack('<I', self.read(32)))[0]
        if kind in (3, 4):
            bits = 32 if kind == 3 else 16
            value = self.read(bits)
            return value - (1 << bits) if value & (1 << (bits - 1)) else value
        if kind == 5:
            return self.read(8)
        if kind == 6:
            return bool(self.read(1))
        if kind == 7:
            return str(self.read(64))
        raise ValueError('Unsupported field type')


def inventory(path):
    document = json.loads(path.read_text(encoding='utf-8-sig'))
    schemas = {}
    counts = collections.Counter()
    errors = []
    actual_flash_events = []
    properties = collections.defaultdict(list)
    projectile_classes = collections.Counter()
    flash_transitions = []
    state = {}
    rounds = []
    current_round = None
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
                else:
                    name, definitions = schemas[reader.read(9)]
                    fields = {name: reader.value(field_type) for field_type, name in definitions}
                    if reader.position != reader.length:
                        raise ValueError('Unread event bits')
                    counts[name] += 1
                    if name == 'round_start':
                        if current_round is not None:
                            current_round['endOrdinal'] = ordinal
                            current_round['status'] = 'Superseded'
                            rounds.append(current_round)
                        current_round = {'startTick': record['tick'], 'startOrdinal': ordinal}
                    elif name == 'round_end' and current_round is not None:
                        current_round.update(endTick=record['tick'], endOrdinal=ordinal,
                            status='Completed' if fields.get('winner') in (2, 3) and fields.get('reason') not in (9, 15) else 'Noncompetitive')
                        rounds.append(current_round)
                        current_round = None
                    if name in ('player_blind', 'flashbang_detonate', 'weapon_fire'):
                        actual_flash_events.append({'ordinal': ordinal, 'tick': record['tick'], 'event': name, 'fields': fields})
            except (ValueError, KeyError) as error:
                errors.append({'ordinal': ordinal, 'error': str(error)})
        elif kind == 'entityDelete':
            state.pop(record['entity'], None)
        elif kind == 'entityUpdate':
            entity = record['entity']
            if 'Grenade' in record['class'] or 'Flash' in record['class']:
                projectile_classes[record['class']] += 1
            previous = state.get(entity)
            # Delta records carry handle=0; only create/full records provide a
            # lifetime serial. Do not reset a player's state on every delta.
            if previous is None or (record['updateType'] == 2 and previous['handle'] != record['handle']):
                previous = {'handle': record['handle'], 'values': {}}
                state[entity] = previous
            for prop in record['properties']:
                name = prop['name']
                value = prop['value']
                if any(term in name.lower() for term in ('flash', 'thrower', 'ownerentity')):
                    observation = {'ordinal': ordinal, 'tick': record['tick'], 'entity': entity,
                        'handle': record['handle'], 'lifetimeSerial': previous['handle'],
                        'class': record['class'], 'updateType': record['updateType'], 'value': value}
                    properties[name].append(observation)
                    if 'flashduration' in name.lower() and isinstance(value, (int, float)) and value > 0:
                        if previous['values'].get(name) != value:
                            flash_transitions.append(observation)
                    previous['values'][name] = value
    if current_round is not None:
        current_round.update(status='Incomplete', endOrdinal=len(document['records']))
        rounds.append(current_round)
    for transition in flash_transitions:
        containing = [r for r in rounds if r['startOrdinal'] < transition['ordinal'] < r['endOrdinal']]
        transition['roundStatus'] = containing[0]['status'] if len(containing) == 1 else 'OutsideOrAmbiguous'
    interesting = {name: fields for name, fields in schemas.values()
        if name in ('player_blind', 'flashbang_detonate', 'weapon_fire')}
    summaries = {}
    for name, observations in properties.items():
        values = [o['value'] for o in observations]
        numeric = [v for v in values if isinstance(v, (int, float))]
        summaries[name] = {'observations': len(values), 'uniqueValues': sorted(set(map(str, values)))[:24],
            'positiveObservations': sum(v > 0 for v in numeric),
            'min': min(numeric, default=None), 'max': max(numeric, default=None), 'samples': observations[:3]}
    return {'source': str(path), 'integrity': document.get('captureIntegrity'),
        'diagnostics': document.get('diagnostics'), 'decodedEvents': sum(counts.values()),
        'eventDecodeErrors': errors, 'actualEventCounts': dict(counts), 'flashEventDefinitions': interesting,
        'actualFlashRelatedEvents': actual_flash_events, 'entityProperties': summaries,
        'projectileClasses': dict(projectile_classes),
        'roundBoundaries': rounds,
        # A changed positive property is a candidate observation, not a certified new flash.
        'positiveFlashDurationTransitions': flash_transitions}


if __name__ == '__main__':
    for argument in sys.argv[1:]:
        print(json.dumps(inventory(pathlib.Path(argument)), indent=2, allow_nan=False))
