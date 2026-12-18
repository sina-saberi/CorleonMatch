"""Offline decoder checks; these are not controlled engine experiments."""
import importlib.util
import pathlib
import unittest

spec = importlib.util.spec_from_file_location('inventory', pathlib.Path(__file__).with_name('inventory.py'))
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


def record(kind, fields, **extra):
    bits = ''.join(format(value, f'0{size}b')[::-1] for value, size in fields)
    value = sum((bit == '1') << i for i, bit in enumerate(bits))
    return dict(kind=kind, bitLength=len(bits), hex=value.to_bytes((len(bits) + 7) // 8, 'little').hex(), **extra)


def schema(name):
    fields = [(1, 9)] + [(c, 8) for c in name.encode() + b'\0'] + [(0, 3)]
    return record('eventSchema', fields, eventCount=1)


class InventoryTests(unittest.TestCase):
    def test_definitions_are_not_occurrences(self):
        result = module.inventory({'records': [schema('weapon_fire')]})
        self.assertIn('weapon_fire', result['definitions'])
        self.assertEqual(result['actualEvents']['weapon_fire'], 0)
        self.assertEqual(result['accuracyRecovery'], 'NoRecordedFireEvents')

    def test_actual_fire_still_does_not_prove_accuracy(self):
        result = module.inventory({'records': [schema('weapon_fire'), record('gameEvent', [(1, 9)])]})
        self.assertEqual(result['actualEvents']['weapon_fire'], 1)
        self.assertEqual(result['accuracyRecovery'], 'Unproven')

    def test_unknown_event_fails_visibly(self):
        result = module.inventory({'records': [record('gameEvent', [(1, 9)])]})
        self.assertEqual(len(result['eventDecodeErrors']), 1)


if __name__ == '__main__':
    unittest.main()
