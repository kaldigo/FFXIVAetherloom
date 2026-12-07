import json
from pathlib import Path
import tempfile
import unittest

from tools.wardrobe_gear_sources import classify_gear_sources


class GearSourceTests(unittest.TestCase):
    def test_overlapping_filters_and_reclaim_vendors(self):
        rows = {
            '10': {'id': 10, 'sources': [{'type': 1, 'data': []}, {'type': 3, 'data': [{'npcId': 123, 'festival': 0}]}]},
            '11': {'id': 11, 'sources': [{'type': 3, 'data': [{'npcId': 1006004, 'festival': 0}]}]},
            '12': {'id': 12, 'sources': [{'type': 2, 'data': [{'trades': [{'currencies': [{'id': 28}, {'id': 27}]}]}]}]},
            '-1': {'id': -1, 'sources': [{'type': 1, 'data': []}]},
        }
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / 'extracts.json').write_text(json.dumps(rows))
            actual = classify_gear_sources(root, {'10': 4, '11': 1}, {28: 'Allagan Tomestone of Poetics'})
        self.assertEqual(actual['10'], ['Crafting', 'Gil vendors', 'PvP'])
        self.assertEqual(actual['11'], ['Online Store'])
        self.assertEqual(actual['12'], ['Hunts', 'Tomestones'])
        self.assertNotIn('-1', actual)

    def test_shipped_source_labels(self):
        path = Path(__file__).resolve().parents[1] / 'Aetherloom/WardrobeGearSources.json'
        rows = json.loads(path.read_text())
        self.assertGreater(len(rows), 10000)
        self.assertTrue(all(int(item) > 0 and names == sorted(set(names)) for item, names in rows.items()))
