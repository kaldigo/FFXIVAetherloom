"""Find gear exclusive to Series Malmstones, excluding alternate acquisition routes.

Retain all series IDs: runtime must know that every occurrence is in the past.
Game shop sheets supplement Teamcraft, which can lag newly returned rewards.
"""
import csv
import json
import re


def rows(directory, name):
    with (directory / (name + '.csv')).open(encoding='utf-8-sig', newline='') as file:
        return list(csv.DictReader(file))


def classify_series(directory, supplemental=None):
    roots, parents, blocked = {}, {}, set()
    for row in rows(directory, 'PvPSeries'):
        series = int(row['#'])
        if series <= 0:
            continue
        for key, value in row.items():
            if re.fullmatch(r'LevelRewards\[\d+\]\.LevelRewardItem\[\d+\]', key):
                item = int(value)
                if item > 0 and item != 36656:  # Trophy Crystals are currency, not exclusive rewards.
                    roots.setdefault(item, set()).add(series)
    if not roots:
        raise ValueError('No series rewards found; check the PvPSeries sheet schema.')
    extracts = json.loads((directory / 'extracts.json').read_text(encoding='utf-8'))
    for row in extracts.values():
        item = row['id']
        for source in row['sources']:
            if source['type'] == 13:
                parents.setdefault(item, set()).update(source['data'])
            elif source['type'] not in (-1, 0, 11, 12, 20):
                # Crafting, trades, purchases, duties, quests, and unknown sources
                # are independent routes. Never infer exclusivity from a PvP label.
                blocked.add(item)
    # Supplemental coffer contents cover extract lag. Rule-breaker IDs come from
    # the game Item sheet (coffer 52604 and its five named attire pieces).
    # These establish provenance only; vendor/alternate-source checks still win.
    for coffer, items in (supplemental or {}).items():
        for item in items:
            parents.setdefault(item, set()).add(int(coffer))
    for row in rows(directory, 'SpecialShop'):
        for key, value in row.items():
            if re.fullmatch(r'Item\[\d+\]\.Item\[\d+\]', key) and int(value) > 0:
                blocked.add(int(value))
    blocked.update(int(row['Item']) for row in rows(directory, 'GilShopItem') if int(row['Item']) > 0)

    def resolve(item, path):
        if item in blocked or item in path:
            return None
        provenance = set(roots.get(item, ()))
        for parent in parents.get(item, ()):
            inherited = resolve(parent, path | {item})
            # Unknown or cyclic alternative containers cannot establish exclusivity.
            if not inherited:
                return None
            provenance.update(inherited)
        return provenance or None

    result = {}
    for row in rows(directory, 'Item'):
        item = int(row['#'])
        if item > 0 and int(row['EquipSlotCategory']) > 0:
            series = resolve(item, set())
            if series:
                result[str(item)] = sorted(series)
    return dict(sorted(result.items(), key=lambda pair: int(pair[0])))
