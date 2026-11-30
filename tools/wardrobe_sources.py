"""Classify acquisition routes for configurable ownership restrictions.

Bits: Online Store=1, seasonal event=2, PvP=4, other gameplay=8, unknown=16.
All known routes are retained so a restricted overlapping route still requires ownership.
"""
import csv
import json
from functools import reduce
from operator import or_

STORE, EVENT, PVP, OTHER, UNKNOWN = 1, 2, 4, 8, 16
PVP_CURRENCIES = {25, 36656, 21067}  # Wolf Marks, Trophy Crystals, Wolf Collars
RECLAIMERS = {1006004, 1006005, 1006006, 1025913}


def classify(directory, supplemental):
    def rows(name):
        with (directory / (name + '.csv')).open(encoding='utf-8-sig', newline='') as file:
            return list(csv.DictReader(file))
    genres = {r['#'] for r in rows('JournalGenre') if r['JournalCategory'] == '97'}
    quests = {int(r['#']) for r in rows('Quest') if int(r['Festival']) or r['JournalGenre'] in genres}
    categories = rows('AchievementCategory')
    events = {r['#'] for r in categories if r['Name'] == 'Seasonal Events'}
    pvp = {r['#'] for r in categories if r['Name'] in {"The Wolves' Den", 'Frontline', 'Rival Wings'}}
    achievements = {int(r['#']): EVENT if r['AchievementCategory'] in events else PVP if r['AchievementCategory'] in pvp else OTHER for r in rows('Achievement')}
    event_shops = {int(r['#']) for r in rows('SpecialShop') if int(r['RequiredFestival']) or int(r['Quest']) in quests}
    masks = {int(r['Item']): EVENT for r in rows('Cabinet') if r['Category'] in {'2', '5', '6', '7', '8'}}
    for release in supplemental:
        for item in release['items']:
            masks[int(item)] = masks.get(int(item), 0) | STORE
    extracts = json.loads((directory / 'extracts.json').read_text(encoding='utf-8'))
    dependencies = {}
    for row in extracts.values():
        item = row['id']
        mask = masks.get(item, 0)
        for source in row['sources']:
            kind, data = source['type'], source['data']
            if kind == 21:
                mask |= STORE
            elif kind == 18:
                mask |= reduce(or_, (EVENT if quest in quests else OTHER for quest in data), 0)
            elif kind == 19:
                mask |= reduce(or_, (achievements.get(achievement, UNKNOWN) for achievement in data), 0)
            elif kind == 3:
                for vendor in data:
                    title = vendor.get('shopName', {}).get('en', '')
                    if vendor['npcId'] in RECLAIMERS and title.startswith('Repurchase'):
                        continue  # Conditional reclaim is not a separate acquisition route.
                    mask |= EVENT if vendor.get('festival') or vendor['npcId'] in {1017613, 1017614, 1017615, 1025913} else OTHER
            elif kind == 2:
                for shop in data:
                    title = shop.get('shopName', {}).get('en', '')
                    if title.startswith('Gender-specific Gear Exchange'):
                        dependencies.setdefault(item, set()).update(c['id'] for trade in shop['trades'] for c in trade['currencies'])
                    elif shop.get('id') in event_shops or title.startswith('Seasonal Event Prizes'):
                        mask |= EVENT
                    else:
                        for trade in shop['trades']:
                            mask |= PVP if any(c['id'] in PVP_CURRENCIES for c in trade['currencies']) else OTHER
            elif kind == 13:
                dependencies.setdefault(item, set()).update(data)
            elif kind in (1, 4, 5, 6, 7, 8, 9, 10, 14, 15, 16, 17, 22, 23):
                mask |= OTHER
            elif kind not in (-1, 0, 11, 12, 20):
                mask |= UNKNOWN
        masks[item] = mask
    def propagate():
        while True:
            changed = False
            for item, parents in dependencies.items():
                expanded = masks.get(item, 0) | reduce(or_, (masks.get(parent, UNKNOWN) for parent in parents), 0)
                if expanded != masks.get(item, 0):
                    masks[item] = expanded
                    changed = True
            if not changed:
                return
    propagate()
    for item in masks:
        if masks[item] == 0:
            masks[item] = UNKNOWN
    propagate()
    return {str(item): mask for item, mask in sorted(masks.items()) if 0 < item <= 0xFFFFFFFF}
