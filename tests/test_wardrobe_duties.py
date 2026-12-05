import json
from pathlib import Path
import tempfile
import unittest

from tools.wardrobe_duties import classify_duties


class WardrobeDutyTests(unittest.TestCase):
    def test_only_direct_drops_and_container_chains_inherit_completion(self):
        def row(item, *sources):
            return {'id': item, 'sources': [{'type': kind, 'data': data} for kind, data in sources]}

        rows = [row(10, (6, [100, 200, 100])), row(11, (13, [10])),
                row(12, (13, [11])), row(13, (2, [{'trades': [{'currencies': [{'id': 10}]}]}])),
                row(14, (1, [{'ingredients': [{'id': 10}]}])), row(15, (13, [999])),
                row(16, (13, [17])), row(17, (13, [16])),
                row(-1, (6, [100])), row(2**32, (6, [100]))]
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / 'extracts.json').write_text(json.dumps({str(r['id']): r for r in rows}))
            self.assertEqual(classify_duties(root), {'10': [100, 200], '11': [100, 200], '12': [100, 200]})

    def test_shipped_catalog_has_multiple_duties_and_positive_ids(self):
        catalog = Path(__file__).resolve().parents[1] / 'Aetherloom/WardrobeDutySources.json'
        rows = json.loads(catalog.read_text())
        self.assertGreater(len(rows), 1000)
        self.assertTrue(all(0 < int(item) <= 0xFFFFFFFF and ids and all(d > 0 for d in ids) for item, ids in rows.items()))
        self.assertTrue(any(len(ids) > 1 for ids in rows.values()))
