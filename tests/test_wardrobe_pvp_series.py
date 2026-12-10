import csv
import json
from pathlib import Path
import tempfile
import unittest

from tools.wardrobe_pvp_series import classify_series


class SeriesTests(unittest.TestCase):
    def test_exclusive_provenance_and_alternate_routes(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)

            def sheet(name, columns, records):
                with (root / (name + '.csv')).open('w', newline='') as file:
                    writer = csv.writer(file)
                    writer.writerow(columns)
                    writer.writerows(records)

            sheet('PvPSeries', ['#', 'LevelRewards[0].LevelRewardItem[0]'],
                  [(0, 0), (1, 100), (2, 200), (3, 100), (4, 36656)])
            sheet('Item', ['#', 'EquipSlotCategory'], [(i, 1) for i in range(1, 13)] + [(100, 0), (200, 0)])
            sheet('SpecialShop', ['#', 'Item[0].Item[0]', 'Item[0].ItemCost[0]'], [(1, 5, 1)])
            sheet('GilShopItem', ['#', 'Item'], [('1.0', 6)])
            entries = {}

            def item(id, *sources):
                entries[str(id)] = {'id': id, 'sources': [{'type': t, 'data': d} for t, d in sources]}

            item(100, (-1, []))
            item(200, (2, []))  # Returned coffer, not just returned individual gear.
            item(1, (13, [100]))
            item(2, (13, [1]))  # Nested coffer provenance.
            item(3, (13, [100]), (1, []))  # Craftable alternative.
            item(4, (13, [200]))
            item(5, (13, [100]))  # Game shop sheets override lagging extracts.
            item(6, (13, [100]))
            item(7, (13, [100, 999]))  # Unknown alternative must fail closed.
            item(8, (13, [9]))
            item(9, (13, [8]))  # Cycle.
            item(10, (13, [100]), (99, []))  # Unknown positive source.
            item(11, (13, [100]), (6, [10]))  # Duty alternative.
            (root / 'extracts.json').write_text(json.dumps(entries))
            self.assertEqual(classify_series(root, {'100': [12]}),
                             {'1': [1, 3], '2': [1, 3], '12': [1, 3]})
            # When the last exclusive coffer returns, an empty catalog is valid:
            # publishing it must revoke all previous exemptions.
            sheet('SpecialShop', ['#', 'Item[0].Item[0]'], [(1, 100)])
            self.assertEqual(classify_series(root, {'100': [12]}), {})
            sheet('PvPSeries', ['#', 'ChangedRewardColumn'], [(1, 100)])
            with self.assertRaises(ValueError):
                classify_series(root)

    def test_bundled_catalog_excludes_returned_gear(self):
        root = Path(__file__).resolve().parents[1]
        catalog = json.loads((root / 'Aetherloom/WardrobePvPSeries.json').read_text())
        for item in (36822, 39360, 41519):
            self.assertNotIn(str(item), catalog)
        for item, series in ((44641, 7), (47203, 9), (52398, 11)):
            self.assertEqual(catalog[str(item)], [series])
