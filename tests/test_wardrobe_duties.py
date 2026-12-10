import copy
import csv
import json
from pathlib import Path
import tempfile
import unittest

from tools.wardrobe_duties import classify_duties, reviewed_duties


class WardrobeDutyTests(unittest.TestCase):
    def test_reviewed_drops_survive_extract_gaps_and_validate_identities(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)

            def sheet(name, fields, values):
                with (root / (name + '.csv')).open('w', newline='') as file:
                    writer = csv.writer(file)
                    writer.writerow(fields)
                    writer.writerows(values)

            sheet('Item', ['#', 'Name', 'EquipSlotCategory'],
                  [(49393, 'Mistwake Cloak of Scouting', 4), (49394, 'Mistwake Gloves of Scouting', 5)])
            sheet('InstanceContent', ['#', 'ContentFinderCondition'], [(103, 1064)])
            sheet('ContentFinderCondition', ['#', 'Name', 'ContentType'], [(1064, 'Mistwake', 2)])
            record = {'instance': 103, 'name': 'Mistwake', 'items': {'49393': 'Mistwake Cloak of Scouting'}}
            # Missing cloak, incomplete upstream gear, and a coffer depending on
            # the reviewed item. No names/prefixes should grant other gear access.
            (root / 'extracts.json').write_text(json.dumps({
                '49394': {'id': 49394, 'sources': []},
                '1': {'id': 1, 'sources': [{'type': 13, 'data': [49393]}]},
            }))
            self.assertEqual(classify_duties(root, [record]), {'1': [103], '49393': [103]})
            for key, value in [('instance', 1064), ('name', 'Other duty'),
                               ('items', {'49394': 'Mistwake Cloak of Scouting'})]:
                invalid = dict(record, **{key: value})
                with self.assertRaises(ValueError):
                    reviewed_duties(root, [invalid])
            duplicate = copy.deepcopy(record)
            self.assertEqual(classify_duties(root, [record, duplicate]), {'1': [103], '49393': [103]})

    def test_bundled_mistwake_gear_has_exact_duty_provenance(self):
        root = Path(__file__).resolve().parents[1]
        records = json.loads((root / 'tools/wardrobe_duty_releases.json').read_text())
        mistwake = next(row for row in records if row['name'] == 'Mistwake')
        catalog = json.loads((root / 'Aetherloom/WardrobeDutySources.json').read_text())
        self.assertEqual(len(mistwake['items']), 55)
        self.assertEqual(mistwake['instance'], 103)
        self.assertEqual(mistwake['items']['49393'], 'Mistwake Cloak of Scouting')
        for item in mistwake['items']:
            self.assertIn(103, catalog[item])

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
