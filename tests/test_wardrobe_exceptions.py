import csv
import json
from pathlib import Path
import tempfile
import unittest

from tools.wardrobe_exceptions import generate
from tools.refresh_wardrobe_exceptions import store_items
from tools.wardrobe_sources import classify, STORE, EVENT, PVP, OTHER, UNKNOWN


class WardrobeExceptionTests(unittest.TestCase):
    def test_collect_ids_are_mapped_to_game_items(self):
        cabinet = [{'#': '1022', 'Item': '52414', 'Category': '10', 'Order': '50857'}]
        collection = {'results': [dict(id=1023, name='Alternative Ruffled Dress',
            category={'id': 10}, order=50857, sources=[dict(type='Premium', text='Online Store')])]}
        self.assertEqual(store_items(cabinet, collection), {'52414': 'Alternative Ruffled Dress'})
        with self.assertRaises(ValueError):
            store_items([], collection)

    def test_normal_sources_win_and_conditional_reclaims_preserve_exemptions(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            for sheet, columns, records in [
                ('Cabinet', ['Category', 'Item'], [[2, 100], [2, 101]]),
                ('JournalGenre', ['#', 'JournalCategory'], [[237, 97]]),
                ('Quest', ['#', 'Festival', 'JournalGenre'], [[1, 0, 237], [2, 0, 5]]),
                ('AchievementCategory', ['#', 'Name'], [[38, 'Seasonal Events']]),
                ('Achievement', ['#', 'AchievementCategory'], []),
                ('SpecialShop', ['#', 'RequiredFestival', 'Quest'], []),
            ]:
                with (root / (sheet + '.csv')).open('w', newline='') as out:
                    writer = csv.writer(out)
                    writer.writerow(columns)
                    writer.writerows(records)

            def source(kind, data):
                return dict(type=kind, data=data)

            store = source(21, {})
            rows = {
                100: [source(18, [1])],
                101: [source(18, [1, 2])],
                102: [store],
                103: [store, source(6, [1])],
                104: [store, source(3, [dict(npcId=1017613, festival=0)])],
                105: [store, source(3, [dict(npcId=123, festival=0)])],
                106: [source(1, [1])],
                108: [source(13, [102])],  # Store-only bundle contents
                109: [store, source(13, [102, 106])],  # Also in a gameplay coffer
                110: [source(13, [108])],  # Nested bundle
                111: [store, source(13, [999])],  # Unknown container requires ownership
            }
            extracts = {i: dict(id=i, sources=s) for i, s in rows.items()}
            (root / 'extracts.json').write_text(json.dumps(extracts))
            self.assertEqual(generate(root, supplemental=[]), [100, 102, 104, 108, 110])
            releases = [dict(items={'105': 'Normal vendor overlap', '107': 'New store release'})]
            self.assertEqual(generate(root, supplemental=releases), [100, 102, 104, 107, 108, 110])

            # Source classification retains overlaps and bundle provenance.
            classified = classify(root, supplemental=[])
            self.assertEqual(classified['100'], EVENT)
            self.assertEqual(classified['101'], EVENT | OTHER)
            self.assertEqual(classified['102'], STORE)
            self.assertEqual(classified['103'], STORE | OTHER)
            self.assertEqual(classified['108'], STORE)
            self.assertEqual(classified['109'], STORE | OTHER)
            self.assertEqual(classified['110'], STORE)
            self.assertEqual(classified['111'], STORE | UNKNOWN)
            pvp_trade = source(2, [dict(id=500, trades=[dict(currencies=[dict(id=25)])])])
            extracts['112'] = dict(id=112, sources=[pvp_trade, source(3, [dict(npcId=1006004, shopName={'en': 'Repurchase Monk Gear'})])])
            extracts['113'] = dict(id=113, sources=[pvp_trade, source(3, [dict(npcId=123)])])
            extracts['114'] = dict(id=114, sources=[source(66, {})])
            extracts['-11100'] = dict(id=-11100, sources=[])
            extracts['4294967296'] = dict(id=4294967296, sources=[])
            (root / 'extracts.json').write_text(json.dumps(extracts))
            classified = classify(root, supplemental=[])
            self.assertEqual(classified['112'], PVP)
            self.assertEqual(classified['113'], PVP | OTHER)
            self.assertEqual(classified['114'], UNKNOWN)
            self.assertNotIn('-11100', classified)
            self.assertNotIn('4294967296', classified)

    def test_shipped_catalog_keeps_distinct_event_and_gameplay_items(self):
        catalog = Path(__file__).resolve().parents[1] / 'Aetherloom/WardrobeExceptions.json'
        items = json.loads(catalog.read_text())
        self.assertIn(13331, items)  # Maiden's Rhapsody
        self.assertIn(6976, items)   # Valentione gear, also sold on the store
        for item in [36335, *range(20628, 20633)]:  # Blackbosom store bundle weapons
            self.assertIn(item, items)
        for item in range(52413, 52418):  # Alternative Dress Attire
            self.assertIn(item, items)
        self.assertNotIn(16068, items)  # GARO weapon available with Wolf Marks
        sources = json.loads((catalog.parent / 'WardrobeSources.json').read_text())
        self.assertTrue(all(0 < int(item) <= 0xFFFFFFFF for item in sources))
        default_exempt = {int(item) for item, mask in sources.items() if mask and not mask & (PVP | OTHER | UNKNOWN)}
        self.assertEqual(default_exempt, set(items))
        self.assertEqual(sources['16068'] & PVP, PVP)  # GARO PvP acquisition
        self.assertNotIn(45057, items)  # Figmental weapon from treasure content
